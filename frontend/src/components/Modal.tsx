import { useEffect, useRef } from "react";
import type { ReactNode } from "react";

interface Props {
  title: string;
  onClose: () => void;
  children: ReactNode;
}

/** Native dialog: focus trap, Escape and backdrop come from the browser. */
export default function Modal({ title, onClose, children }: Props) {
  const ref = useRef<HTMLDialogElement>(null);

  useEffect(() => {
    const dialog = ref.current;
    dialog?.showModal();
    return () => dialog?.close();
  }, []);

  return (
    <dialog
      ref={ref}
      className="modal-box"
      aria-label={title}
      onCancel={(e) => {
        e.preventDefault();
        onClose();
      }}
    >
      <div className="d-flex justify-content-between align-items-center mb-3">
        <h2 className="h5 m-0">{title}</h2>
        <button type="button" className="btn-close" aria-label="Close" onClick={onClose} />
      </div>
      {children}
    </dialog>
  );
}
