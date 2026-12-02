"use client";

import { useEffect, useState } from "react";
import { toast } from "sonner";
import { Button } from "@/components/primitives/button";
import { Input } from "@/components/primitives/input";
import { Textarea } from "@/components/ui/glass/textarea";
import {
  Select,
  SelectContent,
  SelectItem,
  SelectTrigger,
  SelectValue,
} from "@/components/ui/select";
import {
  Sheet,
  SheetContent,
  SheetDescription,
  SheetTitle,
} from "@/components/ui/sheet";
import {
  AdminFormField,
  AdminNotice,
  AdminSheetBody,
  AdminSheetFooter,
  AdminSheetHeader,
  AdminTabs,
  AdminTabsContent,
  AdminTabsList,
  AdminTabsTrigger,
  AdminToggle,
  adminCheckboxClass,
} from "@/components/admin/kit";
import { getAccountApiErrorMessage } from "@/lib/services/accountEmailService";
import {
  getAdminUser,
  updateUserAsAdmin,
  type AdminUserDetails,
} from "@/lib/services/adminService";
interface EditRole {
  id?: string | null;
  name?: string | null;
}

interface EditUserSheetProps {
  userId: string | null;
  roles: EditRole[];
  open: boolean;
  onOpenChange: (open: boolean) => void;
  onSaved: () => void;
}

interface EditForm {
  email: string;
  username: string;
  firstName: string;
  lastName: string;
  bio: string;
  country: string;
  websiteUrl: string;
  twitterUrl: string;
  instagramUrl: string;
  youTubeUrl: string;
  isProfilePublic: boolean;
  showEmail: boolean;
  showLastLogin: boolean;
  showStatistics: boolean;
  primaryRoleId: string;
  roleIds: string[];
  isFederated: boolean;
}

const EMPTY_FORM: EditForm = {
  email: "",
  username: "",
  firstName: "",
  lastName: "",
  bio: "",
  country: "",
  websiteUrl: "",
  twitterUrl: "",
  instagramUrl: "",
  youTubeUrl: "",
  isProfilePublic: true,
  showEmail: false,
  showLastLogin: false,
  showStatistics: true,
  primaryRoleId: "",
  roleIds: [],
  isFederated: false,
};

function formFromUser(user: AdminUserDetails): EditForm {
  const roleIds = user.roleIds ?? [];
  return {
    email: user.email ?? "",
    username: user.username ?? "",
    firstName: user.firstName ?? "",
    lastName: user.lastName ?? "",
    bio: user.bio ?? "",
    country: user.country ?? "",
    websiteUrl: user.websiteUrl ?? "",
    twitterUrl: user.twitterUrl ?? "",
    instagramUrl: user.instagramUrl ?? "",
    youTubeUrl: user.youTubeUrl ?? "",
    isProfilePublic: user.isProfilePublic,
    showEmail: user.showEmail,
    showLastLogin: user.showLastLogin,
    showStatistics: user.showStatistics,
    primaryRoleId: user.primaryRoleId ?? roleIds[0] ?? "",
    roleIds,
    isFederated: user.isFederated,
  };
}

export function EditUserSheet({
  userId,
  roles,
  open,
  onOpenChange,
  onSaved,
}: EditUserSheetProps) {
  const [form, setForm] = useState<EditForm>(EMPTY_FORM);
  const [loading, setLoading] = useState(false);
  const [saving, setSaving] = useState(false);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!open || !userId) {
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);
    getAdminUser(userId)
      .then((user) => {
        if (!cancelled) {
          setForm(formFromUser(user));
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(getAccountApiErrorMessage(err, "Could not load this user."));
        }
      })
      .finally(() => {
        if (!cancelled) {
          setLoading(false);
        }
      });

    return () => {
      cancelled = true;
    };
  }, [open, userId]);

  const selectedRoles = roles.filter((role) => role.id && form.roleIds.includes(role.id));

  const toggleRole = (roleId: string, checked: boolean) => {
    setForm((prev) => {
      const roleIds = checked
        ? Array.from(new Set([...prev.roleIds, roleId]))
        : prev.roleIds.filter((id) => id !== roleId);
      let primaryRoleId = prev.primaryRoleId;
      if (!roleIds.includes(primaryRoleId)) {
        primaryRoleId = roleIds[0] ?? "";
      }
      if (checked && !prev.primaryRoleId) {
        primaryRoleId = roleId;
      }
      return { ...prev, roleIds, primaryRoleId };
    });
  };

  const save = async () => {
    if (!userId || form.isFederated) {
      return;
    }
    setSaving(true);
    setError(null);
    try {
      await updateUserAsAdmin(userId, {
        email: form.email.trim(),
        username: form.username.trim(),
        firstName: form.firstName.trim() || null,
        lastName: form.lastName.trim() || null,
        bio: form.bio.trim() || null,
        country: form.country.trim() || null,
        websiteUrl: form.websiteUrl.trim() || null,
        twitterUrl: form.twitterUrl.trim() || null,
        instagramUrl: form.instagramUrl.trim() || null,
        youTubeUrl: form.youTubeUrl.trim() || null,
        isProfilePublic: form.isProfilePublic,
        showEmail: form.showEmail,
        showLastLogin: form.showLastLogin,
        showStatistics: form.showStatistics,
        primaryRoleId: form.primaryRoleId,
        roleIds: form.roleIds,
      });
      toast.success("User saved");
      onSaved();
      onOpenChange(false);
    } catch (err) {
      setError(getAccountApiErrorMessage(err, "Could not save this user."));
    } finally {
      setSaving(false);
    }
  };

  return (
    <Sheet open={open} onOpenChange={onOpenChange}>
      <SheetContent side="right" variant="glass" className="sm:max-w-lg">
        <AdminSheetHeader>
          <SheetTitle>Edit user</SheetTitle>
          <SheetDescription>
            Change the account, the public profile, and the roles for this person.
          </SheetDescription>
        </AdminSheetHeader>
        <AdminSheetBody className="pt-4">
          {loading ? (
            <p className="text-sm text-white/60">Loading user</p>
          ) : (
            <>
              {error && (
                <AdminNotice tone="danger" className="mb-4">
                  {error}
                </AdminNotice>
              )}
              {form.isFederated && (
                <AdminNotice tone="info" className="mb-4">
                  This account belongs to another instance. Its details stay on that instance.
                </AdminNotice>
              )}
              <AdminTabs defaultValue="account">
                <AdminTabsList aria-label="Edit user sections">
                  <AdminTabsTrigger value="account">Account</AdminTabsTrigger>
                  <AdminTabsTrigger value="profile">Profile</AdminTabsTrigger>
                  <AdminTabsTrigger value="roles">Roles</AdminTabsTrigger>
                </AdminTabsList>
                <AdminTabsContent value="account" className="space-y-4">
                  <AdminFormField label="Email">
                    <Input
                      variant="glass"
                      type="email"
                      value={form.email}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, email: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="Username">
                    <Input
                      variant="glass"
                      value={form.username}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, username: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="First name">
                    <Input
                      variant="glass"
                      value={form.firstName}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, firstName: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="Last name">
                    <Input
                      variant="glass"
                      value={form.lastName}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, lastName: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                </AdminTabsContent>
                <AdminTabsContent value="profile" className="space-y-4">
                  <AdminFormField label="Bio">
                    <Textarea
                      value={form.bio}
                      disabled={form.isFederated}
                      maxLength={500}
                      rows={4}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, bio: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="Country">
                    <Input
                      variant="glass"
                      value={form.country}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, country: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="Website">
                    <Input
                      variant="glass"
                      type="url"
                      value={form.websiteUrl}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, websiteUrl: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="Twitter">
                    <Input
                      variant="glass"
                      type="url"
                      value={form.twitterUrl}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, twitterUrl: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="Instagram">
                    <Input
                      variant="glass"
                      type="url"
                      value={form.instagramUrl}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, instagramUrl: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminFormField label="YouTube">
                    <Input
                      variant="glass"
                      type="url"
                      value={form.youTubeUrl}
                      disabled={form.isFederated}
                      onChange={(event) =>
                        setForm((prev) => ({ ...prev, youTubeUrl: event.target.value }))
                      }
                      className="text-white"
                    />
                  </AdminFormField>
                  <AdminToggle
                    label="Public profile"
                    checked={form.isProfilePublic}
                    disabled={form.isFederated}
                    onCheckedChange={(checked) =>
                      setForm((prev) => ({ ...prev, isProfilePublic: checked }))
                    }
                  />
                  <AdminToggle
                    label="Show email"
                    checked={form.showEmail}
                    disabled={form.isFederated}
                    onCheckedChange={(checked) =>
                      setForm((prev) => ({ ...prev, showEmail: checked }))
                    }
                  />
                  <AdminToggle
                    label="Show last login"
                    checked={form.showLastLogin}
                    disabled={form.isFederated}
                    onCheckedChange={(checked) =>
                      setForm((prev) => ({ ...prev, showLastLogin: checked }))
                    }
                  />
                  <AdminToggle
                    label="Show statistics"
                    checked={form.showStatistics}
                    disabled={form.isFederated}
                    onCheckedChange={(checked) =>
                      setForm((prev) => ({ ...prev, showStatistics: checked }))
                    }
                  />
                </AdminTabsContent>
                <AdminTabsContent value="roles" className="space-y-4">
                  <fieldset className="space-y-2" disabled={form.isFederated}>
                    <legend className="text-sm text-white/70">Roles</legend>
                    {roles.map((role) => {
                      const roleId = role.id ?? "";
                      if (!roleId) {
                        return null;
                      }
                      return (
                        <label key={roleId} className="flex items-center gap-2 text-sm text-white">
                          <input
                            type="checkbox"
                            className={adminCheckboxClass}
                            checked={form.roleIds.includes(roleId)}
                            onChange={(event) => toggleRole(roleId, event.target.checked)}
                          />
                          {role.name}
                        </label>
                      );
                    })}
                  </fieldset>
                  <AdminFormField label="Primary role">
                    <Select
                      value={form.primaryRoleId}
                      onValueChange={(value) =>
                        setForm((prev) => ({ ...prev, primaryRoleId: value }))
                      }
                      disabled={form.isFederated || selectedRoles.length === 0}
                    >
                      <SelectTrigger variant="glass" className="w-full text-white" aria-label="Primary role">
                        <SelectValue placeholder="Choose a primary role" />
                      </SelectTrigger>
                      <SelectContent variant="glass">
                        {selectedRoles.map((role) => (
                          <SelectItem key={role.id} value={role.id ?? ""}>
                            {role.name}
                          </SelectItem>
                        ))}
                      </SelectContent>
                    </Select>
                  </AdminFormField>
                </AdminTabsContent>
              </AdminTabs>
            </>
          )}
        </AdminSheetBody>
        <AdminSheetFooter>
          <Button variant="outline" onClick={() => onOpenChange(false)}>
            Cancel
          </Button>
          <Button
            variant="default"
            onClick={() => void save()}
            disabled={loading || saving || form.isFederated || form.roleIds.length === 0}
          >
            {saving ? "Saving..." : "Save"}
          </Button>
        </AdminSheetFooter>
      </SheetContent>
    </Sheet>
  );
}
