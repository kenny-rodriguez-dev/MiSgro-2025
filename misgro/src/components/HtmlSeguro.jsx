"use client";
import DOMPurify from "dompurify";

// Muestra el texto con formato que escribe el administrador, quitando cualquier código peligroso
export default function HtmlSeguro({ html, className }) {
  const limpio = typeof window === "undefined" ? "" : DOMPurify.sanitize(html || "");
  return <div className={className} dangerouslySetInnerHTML={{ __html: limpio }} />;
}
