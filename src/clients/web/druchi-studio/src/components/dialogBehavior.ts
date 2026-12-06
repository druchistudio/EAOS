import { useEffect, useRef } from "react";

const dialogStack: Array<() => void> = [];

export function useDialogBehavior(onClose: () => void) {
  const ref = useRef<HTMLDivElement>(null);
  const onCloseRef = useRef(onClose);
  onCloseRef.current = onClose;
  useEffect(() => {
    const previous = document.activeElement instanceof HTMLElement ? document.activeElement : null;
    const frame = requestAnimationFrame(() => {
      ref.current?.querySelector<HTMLElement>("input:not([disabled]), select:not([disabled]), textarea:not([disabled])")?.focus();
    });
    const close = () => onCloseRef.current();
    dialogStack.push(close);
    function onKey(event: KeyboardEvent) {
      if (event.key === "Escape" && dialogStack[dialogStack.length - 1] === close) {
        event.preventDefault();
        close();
      }
    }
    document.addEventListener("keydown", onKey);
    return () => {
      cancelAnimationFrame(frame);
      document.removeEventListener("keydown", onKey);
      const index = dialogStack.lastIndexOf(close);
      if (index >= 0)
        dialogStack.splice(index, 1);
      previous?.focus();
    };
  }, []);
  return ref;
}
