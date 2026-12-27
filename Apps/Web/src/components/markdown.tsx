import ReactMarkdown, { type Components } from "react-markdown";
import remarkBreaks from "remark-breaks";
import remarkGfm from "remark-gfm";
import ImageViewer from "@/components/image-viewer";
import remarkImageLinks from "@/lib/util/remark-image-links";
import { isStoredImage } from "@/lib/util/stored-image";

const SAFE_URL = /^(?:https?:\/\/|mailto:)/i;

const components: Components = {
  // El comentario está dentro de una sección, así que sus títulos empiezan en un nivel menor.
  h1: ({ children }) => <h3 className="text-base font-semibold">{children}</h3>,
  h2: ({ children }) => <h4 className="font-semibold">{children}</h4>,
  h3: ({ children }) => <h5 className="font-semibold">{children}</h5>,
  h4: ({ children }) => <h6 className="font-medium">{children}</h6>,
  h5: ({ children }) => <h6 className="font-medium">{children}</h6>,
  h6: ({ children }) => <h6 className="font-medium">{children}</h6>,
  a: ({ href, children }) =>
    href ? (
      <a
        href={href}
        target={/^http/i.test(href) ? "_blank" : undefined}
        rel="noopener noreferrer nofollow"
        className="text-primary underline underline-offset-2"
      >
        {children}
      </a>
    ) : (
      <span>{children}</span>
    ),
  img: ({ src, alt }) =>
    isStoredImage(src) ? (
      <ImageViewer src={src} name={alt || "Imagen"} className="inline-block max-w-full">
        <img
          src={src}
          alt={alt || "Imagen"}
          loading="lazy"
          className="max-h-80 max-w-full rounded-md border object-contain"
        />
      </ImageViewer>
    ) : null,
  ul: ({ children, className }) => (
    <ul className={className ? "flex flex-col gap-1" : "list-disc pl-5"}>{children}</ul>
  ),
  ol: ({ children, start }) => (
    <ol start={start} className="list-decimal pl-5">
      {children}
    </ol>
  ),
  blockquote: ({ children }) => (
    <blockquote className="flex flex-col gap-2 border-l-2 pl-3 text-muted-foreground">
      {children}
    </blockquote>
  ),
  code: ({ children }) => (
    <code className="rounded bg-muted px-1 py-0.5 font-mono text-xs">{children}</code>
  ),
  pre: ({ children }) => (
    <pre className="overflow-x-auto rounded-md bg-muted p-2 wrap-normal [&_code]:p-0">
      {children}
    </pre>
  ),
  table: ({ children }) => (
    <div className="overflow-x-auto">
      <table className="wrap-normal [&_td]:border [&_td]:px-2 [&_td]:py-1 [&_th]:border [&_th]:bg-muted [&_th]:px-2 [&_th]:py-1">
        {children}
      </table>
    </div>
  ),
};

/**
 * Muestra Markdown escrito por una persona. El HTML aparece como texto y solo se enlaza a
 * direcciones web y de correo. De las imágenes, solo se cargan las subidas a TaskFlow.
 */
export default function Markdown({ children }: { children: string }) {
  return (
    <div className="flex min-w-0 flex-col gap-2 text-sm wrap-anywhere">
      <ReactMarkdown
        remarkPlugins={[remarkGfm, remarkBreaks, remarkImageLinks]}
        remarkRehypeOptions={{ footnoteLabel: "Notas" }}
        urlTransform={(url, key) =>
          SAFE_URL.test(url) || (key === "src" && isStoredImage(url)) ? url : ""
        }
        components={components}
      >
        {children}
      </ReactMarkdown>
    </div>
  );
}
