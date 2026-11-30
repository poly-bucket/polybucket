"use client";

import { useCallback, useEffect, useState } from "react";
import { useRouter } from "next/navigation";
import { LogOut, MonitorSmartphone } from "lucide-react";
import { toast } from "sonner";
import { useAuth } from "@/contexts/AuthContext";
import { Button } from "@/components/primitives/button";
import {
  Dialog,
  DialogContent,
  DialogDescription,
  DialogFooter,
  DialogHeader,
  DialogTitle,
} from "@/components/ui/dialog";
import {
  AdminEmptyState,
  AdminSection,
  StatusPill,
} from "@/components/admin/kit";
import { ListRowSkeleton } from "@/components/ui/skeletons";
import {
  getActiveSessions,
  revokeAllSessions,
  revokeSession,
  type ActiveSession,
} from "@/lib/services/dangerZoneService";

function formatDate(value: string) {
  return new Date(value).toLocaleString(undefined, {
    dateStyle: "medium",
    timeStyle: "short",
  });
}

export function ActiveSessionsSection() {
  const { logout } = useAuth();
  const router = useRouter();
  const [sessionsLoading, setSessionsLoading] = useState(true);
  const [sessions, setSessions] = useState<ActiveSession[]>([]);
  const [revokingSessionId, setRevokingSessionId] = useState<string | null>(null);
  const [revokeOpen, setRevokeOpen] = useState(false);
  const [revoking, setRevoking] = useState(false);

  useEffect(() => {
    let cancelled = false;
    void (async () => {
      try {
        setSessionsLoading(true);
        const next = await getActiveSessions();
        if (!cancelled) {
          setSessions(next);
        }
      } catch {
        if (!cancelled) {
          setSessions([]);
        }
      } finally {
        if (!cancelled) {
          setSessionsLoading(false);
        }
      }
    })();
    return () => {
      cancelled = true;
    };
  }, []);

  const signOutAndGoLogin = useCallback(() => {
    logout();
    router.push("/login");
  }, [logout, router]);

  const handleRevokeSession = async (sessionId: string) => {
    setRevokingSessionId(sessionId);
    try {
      await revokeSession(sessionId);
      setSessions((prev) => prev.filter((s) => s.sessionId !== sessionId));
      toast.success("Session signed out");
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Could not sign out the session");
    } finally {
      setRevokingSessionId(null);
    }
  };

  const handleRevokeAll = async () => {
    setRevoking(true);
    try {
      await revokeAllSessions();
      toast.success("All sessions have been signed out");
      setRevokeOpen(false);
      signOutAndGoLogin();
    } catch (e) {
      toast.error(e instanceof Error ? e.message : "Could not revoke sessions");
    } finally {
      setRevoking(false);
    }
  };

  return (
    <>
      <AdminSection
        icon={MonitorSmartphone}
        title="Active sessions"
        description="Devices and browsers that are signed in to your account. Sign out any that you do not recognize."
        status={
          sessionsLoading ? null : (
            <StatusPill tone="neutral" dot={false}>
              <span className="font-mono tabular-nums">{sessions.length}</span>
              {sessions.length === 1 ? " session" : " sessions"}
            </StatusPill>
          )
        }
        bodyClassName="px-0 pb-0 pt-0"
      >
        {sessionsLoading ? (
          <ListRowSkeleton count={3} showIcon={false} className="px-5 py-3" />
        ) : sessions.length === 0 ? (
          <AdminEmptyState
            icon={MonitorSmartphone}
            title="No active sessions found"
            description="Sessions appear here after you sign in on a device."
          />
        ) : (
          <ul className="divide-y divide-white/[0.06]">
            {sessions.map((session) => (
              <li
                key={session.sessionId}
                className="flex flex-wrap items-center gap-x-4 gap-y-2 px-5 py-3.5 transition-colors hover:bg-white/[0.03]"
              >
                <span
                  className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-white/[0.07] text-white/60"
                  aria-hidden
                >
                  <MonitorSmartphone className="size-4" />
                </span>
                <div className="min-w-0 flex-1">
                  <p className="font-mono text-sm text-white">{session.createdByIp}</p>
                  <p className="text-xs text-white/55">
                    Started {formatDate(session.createdAt)}
                    <span className="mx-1.5 text-white/25" aria-hidden>
                      /
                    </span>
                    Expires {formatDate(session.expiresAt)}
                  </p>
                </div>
                <Button
                  type="button"
                  variant="outline"
                  size="sm"
                  disabled={revokingSessionId === session.sessionId}
                  onClick={() => void handleRevokeSession(session.sessionId)}
                >
                  {revokingSessionId === session.sessionId ? "Revoking…" : "Revoke"}
                </Button>
              </li>
            ))}
          </ul>
        )}
      </AdminSection>

      <AdminSection
        icon={LogOut}
        title="Sign out everywhere"
        description="Sign out of every session, including this one. You must sign in again on each device."
        actions={
          <Button
            type="button"
            variant="outline"
            size="sm"
            className="border-amber-400/40 text-amber-100 hover:bg-amber-400/10"
            onClick={() => setRevokeOpen(true)}
          >
            <LogOut className="size-4" />
            Sign out of all sessions
          </Button>
        }
        className="[&>header]:border-b-0"
        bodyClassName="hidden"
      >
        {null}
      </AdminSection>

      <Dialog open={revokeOpen} onOpenChange={setRevokeOpen}>
        <DialogContent className="border-white/20 bg-zinc-950/95 text-white">
          <DialogHeader>
            <DialogTitle>Sign out everywhere?</DialogTitle>
            <DialogDescription className="text-white/70">
              This signs out every session, including this one. You will go to the sign-in page.
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="gap-2 sm:gap-0">
            <Button type="button" variant="ghost" onClick={() => setRevokeOpen(false)}>
              Cancel
            </Button>
            <Button
              type="button"
              variant="glass"
              disabled={revoking}
              onClick={() => void handleRevokeAll()}
            >
              {revoking ? "Signing out…" : "Confirm"}
            </Button>
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </>
  );
}
