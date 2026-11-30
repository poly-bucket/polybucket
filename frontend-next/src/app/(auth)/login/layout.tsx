import type { Metadata } from "next";

export const metadata: Metadata = {
  title: "Sign in | Polybucket",
};

export default function LoginLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  return (
    <div className="fixed inset-0 z-10 flex justify-center overflow-y-auto px-4">{children}</div>
  );
}
