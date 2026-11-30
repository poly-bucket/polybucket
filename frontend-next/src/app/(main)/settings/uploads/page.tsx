import { redirect } from "next/navigation";

export default function UploadsSettingsPage() {
  redirect("/settings/content?tab=uploads");
}
