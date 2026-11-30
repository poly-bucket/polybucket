"use client";

import { useCallback, useState, useSyncExternalStore } from "react";

function subscribe(onChange: () => void) {
  window.addEventListener("popstate", onChange);
  return () => window.removeEventListener("popstate", onChange);
}

function getSearch() {
  return window.location.search;
}

function getServerSearch() {
  return "";
}

export function useTabParam(
  defaultTab: string,
  validTabs: readonly string[]
): [string, (tab: string) => void] {
  const [selected, setSelected] = useState<string | null>(null);
  const search = useSyncExternalStore(subscribe, getSearch, getServerSearch);
  const requested = new URLSearchParams(search).get("tab");
  const fromUrl =
    requested && validTabs.includes(requested) ? requested : defaultTab;
  const tab = selected ?? fromUrl;

  const updateTab = useCallback((next: string) => {
    setSelected(next);
    const url = new URL(window.location.href);
    url.searchParams.set("tab", next);
    window.history.replaceState(window.history.state, "", url);
  }, []);

  return [tab, updateTab];
}
