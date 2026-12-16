import { useState } from "react";
import { demoNoticeSeen, markDemoNoticeSeen } from "../api/session";
import Modal from "./Modal";

/** Shown once after sign-in: everything in this app is simulated sample data. */
export default function DemoNotice() {
  const [open, setOpen] = useState(() => !demoNoticeSeen());

  if (!open) return null;

  function close() {
    markDemoNoticeSeen();
    setOpen(false);
  }

  return (
    <Modal title="Demo only: not real data" onClose={close}>
      <p>
        PetroOps is a portfolio project. Every well, field, production figure and user in this
        application is <strong>simulated sample data</strong>. It does not describe a real company,
        field or operation.
      </p>
      <p className="text-secondary small">
        You can create, submit and approve reports freely. Nothing here affects real data.
      </p>
      <div className="text-end">
        <button type="button" className="btn btn-primary" onClick={close}>
          I understand
        </button>
      </div>
    </Modal>
  );
}
