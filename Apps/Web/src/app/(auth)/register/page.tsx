import RegisterForm from "@/components/auth/form-register";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import Link from "next/link";
import Image from "next/image";
import logo from "@/../public/logo-claro.svg";

export default function RegisterPage() {
  return (
    <main>
      <div className="flex min-h-svh flex-col items-center justify-center gap-6 bg-muted p-6 md:p-10">
        <div className="flex w-full max-w-sm flex-col gap-6">
          <Link href="/" className="flex items-center gap-2 self-center font-medium">
            <Image src={logo} alt="TaskFlow" width="200" />
          </Link>
          <Card>
            <CardHeader className="text-center">
              <CardTitle className="text-xl">Crear cuenta</CardTitle>
              <CardDescription>Llena los datos para crearte una cuenta</CardDescription>
            </CardHeader>
            <CardContent>
              <RegisterForm />
            </CardContent>
          </Card>
        </div>
      </div>
    </main>
  );
}
