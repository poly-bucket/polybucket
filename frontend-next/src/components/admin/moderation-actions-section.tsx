"use client";

import Link from "next/link";
import { ArrowUpRight, ListChecks, ShieldCheck } from "lucide-react";
import { AdminSection } from "@/components/admin/kit";

const LINKS = [
  {
    href: "/moderation/settings",
    label: "Open moderation settings",
    hint: "Auto-approve, upload moderation, and related flags.",
    icon: ShieldCheck,
  },
  {
    href: "/moderation/models",
    label: "Open model queue",
    hint: "Review models that are waiting for approval.",
    icon: ListChecks,
  },
];

export function ModerationActionsSection() {
  return (
    <AdminSection
      icon={ShieldCheck}
      title="Moderation Actions"
      description="Manage models awaiting moderation"
    >
      <p className="pt-4 text-sm text-white/70">
        Workflow settings (auto-approve, upload moderation, and related flags) are
        configured in the Moderation Control Panel.
      </p>
      <div className="mt-4 grid gap-3 sm:grid-cols-2">
        {LINKS.map(({ href, label, hint, icon: Icon }) => (
          <Link
            key={href}
            href={href}
            className="group flex items-start gap-3 rounded-xl border border-white/10 bg-white/[0.04] p-4 transition-colors hover:border-primary/40 hover:bg-white/[0.07] focus-visible:outline-none focus-visible:ring-2 focus-visible:ring-primary"
          >
            <span
              className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-white/10 text-white/80"
              aria-hidden
            >
              <Icon className="size-4" />
            </span>
            <span className="min-w-0 flex-1">
              <span className="block text-sm font-medium text-white">{label}</span>
              <span className="mt-0.5 block text-[13px] text-white/55">{hint}</span>
            </span>
            <ArrowUpRight
              className="size-4 text-white/40 transition-colors group-hover:text-primary"
              aria-hidden
            />
          </Link>
        ))}
      </div>
    </AdminSection>
  );
}
