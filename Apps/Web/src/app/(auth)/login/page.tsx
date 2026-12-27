import LoginForm from "@/components/auth/form-login";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { TaskDaily01Icon } from "@hugeicons/core-free-icons";
import { HugeiconsIcon } from "@hugeicons/react";
import Link from "next/link";

export default function LoginPage() {
    return (
        <main>
            <div className="flex min-h-svh flex-col items-center justify-center gap-6 bg-muted p-6 md:p-10">
                <div className="flex w-full max-w-sm flex-col gap-6">
                    <Link href="/" className="flex items-center gap-2 self-center font-medium">
                        <span className="flex size-6 items-center justify-center rounded-md bg-sidebar-primary text-primary-foreground">
                            <HugeiconsIcon icon={TaskDaily01Icon} className="size-4" />
                        </span>
                        TaskFlow
                    </Link>
                    <Card>
                        <CardHeader className="text-center">
                            <CardTitle className="text-xl">Bienvenide de vuelta</CardTitle>
                            <CardDescription>Inicia sesión con tu cuenta</CardDescription>
                        </CardHeader>
                        <CardContent>
                            <LoginForm />
                        </CardContent>
                    </Card>
                </div>
            </div>
        </main>
    );
}
