"use client";

import { useEffect, useState } from "react";
import Link from "next/link";
import { ArrowRight, Check, Circle, Rocket } from "lucide-react";
import {
  getCategories,
  getSiteSettings,
  getUsers,
} from "@/lib/services/adminService";
import { getStorageSettings } from "@/lib/services/storageService";
import { getEmailSettings } from "@/lib/services/emailService";
import { AdminSection } from "@/components/admin/kit";
import { cn } from "@/lib/utils";

type StepState = "loading" | "done" | "todo" | "unknown";

interface ChecklistStep {
  id: string;
  title: string;
  description: string;
  href: string;
  state: StepState;
}

const STEP_DEFINITIONS: Omit<ChecklistStep, "state">[] = [
  {
    id: "identity",
    title: "Name your site",
    description: "Set a site name and a contact email visitors can reach.",
    href: "/admin/system",
  },
  {
    id: "storage",
    title: "Connect object storage",
    description: "Model files and images need a bucket to live in.",
    href: "/admin/system?tab=storage",
  },
  {
    id: "email",
    title: "Set up outgoing email",
    description: "Needed for invites, password resets, and email verification.",
    href: "/admin/system?tab=email",
  },
  {
    id: "categories",
    title: "Create your first categories",
    description: "Categories help people browse and filter the library.",
    href: "/admin/models?tab=categories",
  },
  {
    id: "people",
    title: "Invite a second person",
    description: "Create an account for a teammate or a first member.",
    href: "/admin/users",
  },
];

async function settle<T>(read: () => Promise<T>): Promise<T | undefined> {
  try {
    return await read();
  } catch {
    return undefined;
  }
}

function toState(known: boolean, done: boolean): StepState {
  if (!known) return "unknown";
  return done ? "done" : "todo";
}

export function SetupChecklist() {
  const [states, setStates] = useState<Record<string, StepState> | null>(null);

  useEffect(() => {
    let cancelled = false;
    Promise.all([
      settle(() => getSiteSettings()),
      settle(() => getStorageSettings()),
      settle(() => getEmailSettings()),
      settle(() => getCategories(1, 1)),
      settle(() => getUsers(1, 2)),
    ]).then(([site, storage, email, categories, users]) => {
      if (cancelled) return;
      setStates({
        identity: toState(
          site !== undefined,
          Boolean(site?.siteName?.trim() && site?.contactEmail?.trim())
        ),
        storage: toState(storage !== undefined, Boolean(storage?.isConfigured)),
        email: toState(email !== undefined, Boolean(email?.isConfigured)),
        categories: toState(
          categories !== undefined,
          (categories?.totalCount ?? 0) > 0
        ),
        people: toState(users !== undefined, (users?.totalCount ?? 0) > 1),
      });
    });
    return () => {
      cancelled = true;
    };
  }, []);

  if (!states) return null;

  const steps: ChecklistStep[] = STEP_DEFINITIONS.map((step) => ({
    ...step,
    state: states[step.id] ?? "unknown",
  }));
  const known = steps.filter((s) => s.state !== "unknown");
  const doneCount = known.filter((s) => s.state === "done").length;
  const allDone = known.length > 0 && doneCount === known.length;

  if (known.length === 0 || allDone) return null;

  const percent = Math.round((doneCount / known.length) * 100);

  return (
    <AdminSection
      icon={Rocket}
      title="Finish setting up your instance"
      description="These steps get a new PolyBucket ready for its first members."
      status={
        <span className="font-mono text-xs tabular-nums text-white/60">
          {doneCount}/{known.length} done
        </span>
      }
    >
      <div
        className="admin-ruler relative mt-3 h-1.5 overflow-hidden rounded-full bg-white/10"
        role="progressbar"
        aria-label="Setup progress"
        aria-valuemin={0}
        aria-valuemax={100}
        aria-valuenow={percent}
      >
        <div
          className="h-full rounded-full bg-primary transition-[width] duration-500"
          style={{ width: `${percent}%` }}
        />
      </div>
      <ul className="mt-2 divide-y divide-white/[0.07]">
        {steps
          .filter((s) => s.state !== "unknown")
          .map((step) => {
            const done = step.state === "done";
            return (
              <li key={step.id}>
                <Link
                  href={step.href}
                  className="group flex items-center gap-3 rounded-md py-3 outline-none transition-colors focus-visible:ring-2 focus-visible:ring-ring/60"
                >
                  <span
                    className={cn(
                      "flex size-6 shrink-0 items-center justify-center rounded-full ring-1 ring-inset",
                      done
                        ? "bg-emerald-400/15 text-emerald-300 ring-emerald-400/30"
                        : "text-white/40 ring-white/20"
                    )}
                    aria-hidden
                  >
                    {done ? (
                      <Check className="size-3.5" />
                    ) : (
                      <Circle className="size-2 fill-current" />
                    )}
                  </span>
                  <span className="min-w-0 flex-1">
                    <span
                      className={cn(
                        "block text-sm font-medium",
                        done ? "text-white/50 line-through" : "text-white"
                      )}
                    >
                      {step.title}
                    </span>
                    {!done && (
                      <span className="block text-[13px] text-white/55">
                        {step.description}
                      </span>
                    )}
                  </span>
                  {!done && (
                    <ArrowRight
                      className="size-4 shrink-0 text-white/30 transition-transform group-hover:translate-x-0.5 group-hover:text-white/70"
                      aria-hidden
                    />
                  )}
                </Link>
              </li>
            );
          })}
      </ul>
    </AdminSection>
  );
}
