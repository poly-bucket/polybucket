import { redirect } from "next/navigation";

export default function LayoutPreferencesPage() {
  redirect("/settings/preferences?tab=layout");
}
