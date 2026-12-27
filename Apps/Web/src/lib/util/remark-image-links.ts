import { isStoredImage } from "./stored-image";

interface MarkdownNode {
  type: string;
  value?: string;
  alt?: string | null;
  url?: string;
  children?: MarkdownNode[];
}

/**
 * Cambia cada imagen por un enlace a ella: cargarla revelaría la dirección IP de quien lee al
 * sitio que la aloja. Dentro de otro enlace queda solo su texto. Las imágenes subidas a TaskFlow
 * no cambian.
 */
export default function remarkImageLinks() {
  return (tree: MarkdownNode) => replaceImages(tree, false);
}

function replaceImages(node: MarkdownNode, insideLink: boolean) {
  const inLink = insideLink || node.type === "link" || node.type === "linkReference";

  node.children = node.children?.map((child) => {
    if (child.type !== "image" && child.type !== "imageReference") {
      replaceImages(child, inLink);
      return child;
    }
    const text = { type: "text", value: child.alt || child.url || "Imagen" };
    if (inLink) return text;
    if (child.type === "image" && isStoredImage(child.url)) return child;
    return {
      ...child,
      type: child.type === "image" ? "link" : "linkReference",
      children: [text],
    };
  });
}
