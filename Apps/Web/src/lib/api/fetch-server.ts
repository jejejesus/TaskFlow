import "server-only";
import { Agent, fetch as undiciFetch } from "undici";

const localDevelopmentAgent = new Agent({ connect: { rejectUnauthorized: false } });

export function fetchServerApi(url: string, init: RequestInit = {}): Promise<Response> {
  const target = new URL(url);
  const localHttps =
    process.env.NODE_ENV === "development" &&
    target.protocol === "https:" &&
    ["localhost", "127.0.0.1", "[::1]"].includes(target.hostname);

  if (!localHttps) return fetch(url, init);

  return undiciFetch(url, {
    ...init,
    redirect: "manual",
    dispatcher: localDevelopmentAgent,
  } as any) as unknown as Promise<Response>;
}
