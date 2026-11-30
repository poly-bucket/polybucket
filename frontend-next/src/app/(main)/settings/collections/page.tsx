import { redirect } from "next/navigation";

export default function CollectionsSettingsPage() {
  redirect("/settings/content?tab=collections");
}
