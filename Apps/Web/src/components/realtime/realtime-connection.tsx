"use client";

import { startTransition, useEffect, useRef, useSyncExternalStore } from "react";
import { useRouter } from "next/navigation";
import { useRealtimeRefresh } from "@/hooks/use-realtime";
import {
  getReloadDelay,
  pageRefresh,
  publishRealtimeEvent,
  type RealtimeEvent,
} from "@/lib/realtime";

/** Avisos sobre la propia conexión: ya funciona, o sigue viva. */
type ConnectionEvent = { type: "ready" } | { type: "ping" };

const FIRST_RETRY_MS = 2_000;
const MAX_RETRY_MS = 5 * 60_000;
/** La API envía una señal cada 25 segundos; sin ninguna, la conexión se cortó sin avisar. */
const SILENCE_MS = 60_000;
/**
 * Con HTTP/1.1 el navegador solo permite seis conexiones por sitio entre todas sus pestañas, así
 * que las ocultas cierran la suya. Lo hacen antes si otra se conecta.
 */
const HIDDEN_MS = 30_000;

/** Mantiene la conexión en tiempo real de la pestaña y actualiza la página cuando alguien lo pide. */
export default function RealtimeConnection() {
  const router = useRouter();
  const lastRefresh = useRef(0);
  const refreshDue = useSyncExternalStore(
    pageRefresh.subscribe,
    () => {
      const { requested, forced, holds } = pageRefresh.get();
      return requested && (forced || holds === 0);
    },
    () => false,
  );

  // La barra lateral muestra los equipos y proyectos en todas las páginas.
  useRealtimeRefresh(({ type }) => type === "project" || type === "access" || type === "resync");

  useEffect(() => {
    if (!refreshDue) return;

    const timer = setTimeout(() => {
      lastRefresh.current = Date.now();
      pageRefresh.start();
      startTransition(() => router.refresh());
    }, getReloadDelay(lastRefresh.current));

    return () => clearTimeout(timer);
  }, [refreshDue, router]);

  useEffect(connect, []);

  return null;
}

function connect() {
  let source: EventSource | null = null;
  let retryTimer: number | undefined;
  let silenceTimer: number | undefined;
  let hiddenTimer: number | undefined;
  let failures = 0;
  // Lo que cambie sin conexión se pide completo al recuperarla.
  let missedChanges = false;
  const otherTabs = new BroadcastChannel("realtime");
  otherTabs.onmessage = () => {
    if (document.hidden) close();
  };

  function open() {
    window.clearTimeout(retryTimer);
    if (source || document.hidden) return;

    otherTabs.postMessage("open");
    source = new EventSource("/api/events");
    source.onmessage = handleMessage;
    source.onerror = retry;
    waitForSignal();
  }

  function close() {
    window.clearTimeout(retryTimer);
    window.clearTimeout(silenceTimer);
    source?.close();
    source = null;
    missedChanges = true;
  }

  // EventSource no reintenta si la respuesta fue un error, así que se hace aquí en todos los casos.
  function retry() {
    close();
    const delay = Math.min(FIRST_RETRY_MS * 2 ** failures, MAX_RETRY_MS);
    failures += 1;
    // Al azar, para que no lleguen todos juntos cuando la API vuelve.
    retryTimer = window.setTimeout(open, delay * (0.5 + Math.random() / 2));
  }

  function waitForSignal() {
    window.clearTimeout(silenceTimer);
    silenceTimer = window.setTimeout(retry, SILENCE_MS);
  }

  function handleMessage({ data }: MessageEvent<string>) {
    waitForSignal();
    const event = JSON.parse(data) as RealtimeEvent | ConnectionEvent;

    if (event.type === "ready") {
      failures = 0;
      if (missedChanges) publishRealtimeEvent({ type: "resync" });
      missedChanges = false;
    } else if (event.type !== "ping") {
      publishRealtimeEvent(event);
    }
  }

  function reopen() {
    if (source) return;
    failures = 0;
    open();
  }

  function handleVisibility() {
    window.clearTimeout(hiddenTimer);
    if (document.hidden) hiddenTimer = window.setTimeout(close, HIDDEN_MS);
    else reopen();
  }

  open();
  document.addEventListener("visibilitychange", handleVisibility);
  window.addEventListener("online", reopen);

  return () => {
    document.removeEventListener("visibilitychange", handleVisibility);
    window.removeEventListener("online", reopen);
    window.clearTimeout(hiddenTimer);
    otherTabs.close();
    close();
  };
}
