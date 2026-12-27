import { useRouter } from "next/dist/client/components/navigation";
import { useState, useTransition } from "react";
import TaskFormDrawer from "../my-tasks-page/task-form-drawer";
import { Button } from "../ui/button";
export default function CallSideBarButton() {
    const router = useRouter();
    const [, startTransition] = useTransition();
    const [formOpen, setFormOpen] = useState(false);

    return (
        <>
            <Button onClick={() => setFormOpen(true)}>Crear tarea</Button>
            <TaskFormDrawer
                open={formOpen}
                onOpenChange={setFormOpen}
                task={null}
                onSaved={() => startTransition(() => router.refresh())}
            />
        </>
    );
}
