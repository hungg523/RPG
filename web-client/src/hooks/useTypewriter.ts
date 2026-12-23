import { useCallback, useEffect, useState } from "react";

/** Reveals `text` progressively; `complete()` jumps to the end. Restarts whenever `text` changes. */
export function useTypewriter(text: string, charsPerSecond = 45) {
  const [shown, setShown] = useState(0);

  useEffect(() => {
    setShown(0);
    if (!text) return;
    const started = performance.now();
    let raf = 0;
    const step = (now: number) => {
      const n = Math.min(text.length, Math.floor(((now - started) / 1000) * charsPerSecond));
      setShown(n);
      if (n < text.length) raf = requestAnimationFrame(step);
    };
    raf = requestAnimationFrame(step);
    return () => cancelAnimationFrame(raf);
  }, [text, charsPerSecond]);

  const complete = useCallback(() => setShown(text.length), [text]);
  const done = shown >= text.length;
  return { visible: done ? text : text.slice(0, shown), done, complete };
}
