"use client"

import Link from "next/link"
import { usePathname } from "next/navigation"
import type { PanelNavItemContribution } from "@/lib/plugins/types"
import { cn } from "@/lib/utils"
import {
  Sidebar,
  SidebarContent,
  SidebarGroup,
  SidebarGroupContent,
  SidebarGroupLabel,
  SidebarHeader,
  SidebarInset,
  SidebarMenu,
  SidebarMenuButton,
  SidebarMenuItem,
  SidebarProvider,
  SidebarTrigger,
  useSidebar,
} from "@/components/ui/glass/sidebar"
export type PanelNavItem = PanelNavItemContribution

export interface PanelLayoutProps {
  title: string
  description?: string
  navItems: PanelNavItemContribution[]
  children: React.ReactNode
}

function getGroupedNavItems<T extends { group: string }>(
  items: T[]
): { group: string; items: T[] }[] {
  const groupMap = new Map<string, T[]>()
  const groupOrder: string[] = []
  for (const item of items) {
    if (!groupMap.has(item.group)) {
      groupOrder.push(item.group)
    }
    const existing = groupMap.get(item.group) ?? []
    existing.push(item)
    groupMap.set(item.group, existing)
  }
  return groupOrder.map((group) => ({ group, items: groupMap.get(group) ?? [] }))
}

function PanelLayoutInset({
  title,
  children,
}: {
  title: string
  children: React.ReactNode
}) {
  const { state, isMobile } = useSidebar()
  const showInsetHeader = isMobile || state === "collapsed"

  return (
    <SidebarInset className="min-w-0 overflow-x-hidden">
      {showInsetHeader && (
        <header className="flex h-14 shrink-0 items-center gap-2 border-b border-white/10 px-4">
          <SidebarTrigger className="text-white/70 hover:text-white" />
          <span className="text-sm font-medium text-white">{title}</span>
        </header>
      )}
      <main className="min-w-0 flex-1 overflow-auto p-4 md:p-6 lg:px-8">
        <div className="mx-auto w-full max-w-7xl">{children}</div>
      </main>
    </SidebarInset>
  )
}

export function PanelLayout({
  title,
  description,
  navItems,
  children,
}: PanelLayoutProps) {
  const pathname = usePathname()
  const groups = getGroupedNavItems(navItems)

  return (
    <SidebarProvider>
      <Sidebar variant="glass" className="border-r border-white/20">
        <SidebarHeader className="border-b border-white/10 p-4">
          <div className="flex items-center gap-2">
            <SidebarTrigger className="text-white/70 hover:text-white" />
            <div>
              <h1 className="text-lg font-semibold text-white">{title}</h1>
              {description && (
                <p className="text-xs text-white/60">{description}</p>
              )}
            </div>
          </div>
        </SidebarHeader>
        <SidebarContent>
          {groups.map(({ group, items }) => (
            <SidebarGroup key={group}>
              <SidebarGroupLabel className="px-3 pb-2 pt-4 font-mono text-[11px] font-medium uppercase tracking-[0.16em] text-white/45">
                {group}
              </SidebarGroupLabel>
              <SidebarGroupContent>
                <SidebarMenu>
                  {items.map((item) => {
                    const Icon = item.icon
                    const isActive =
                      pathname === item.path ||
                      pathname?.startsWith(`${item.path}/`)
                    return (
                      <SidebarMenuItem key={item.id}>
                        <SidebarMenuButton asChild isActive={isActive}>
                          <Link
                            href={item.path}
                            aria-current={isActive ? "page" : undefined}
                            className={cn(
                              "relative flex items-center gap-2 rounded-md px-3 py-2 text-sm transition-colors",
                              isActive &&
                                "before:absolute before:inset-y-1.5 before:left-0 before:w-0.5 before:rounded-full before:bg-primary"
                            )}
                          >
                            <Icon className="h-4 w-4 shrink-0" />
                            <span className="truncate">{item.label}</span>
                            {item.activityDot && (
                              <span
                                className={cn(
                                  "h-2 w-2 shrink-0 rounded-full bg-sky-400",
                                  !item.badge && "ml-auto"
                                )}
                              >
                                <span className="sr-only">New activity</span>
                              </span>
                            )}
                            {item.badge && (
                              <span className="ml-auto rounded-full bg-primary/20 px-1.5 py-0.5 font-mono text-[11px] tabular-nums">
                                {item.badge}
                              </span>
                            )}
                          </Link>
                        </SidebarMenuButton>
                      </SidebarMenuItem>
                    )
                  })}
                </SidebarMenu>
              </SidebarGroupContent>
            </SidebarGroup>
          ))}
        </SidebarContent>
      </Sidebar>
      <PanelLayoutInset title={title}>{children}</PanelLayoutInset>
    </SidebarProvider>
  )
}
