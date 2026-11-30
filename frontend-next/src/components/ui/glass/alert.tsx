"use client"

import * as React from "react"
import { cn } from "@/lib/utils"

/**
 * Glass UI Alert - a short message on a glassy surface.
 */
export const Alert = React.forwardRef<HTMLDivElement, React.ComponentProps<"div">>(
  ({ className, ...props }, ref) => {
    return (
      <div
        ref={ref}
        role="alert"
        className={cn(
          "glass-bg rounded-lg border border-red-400/35 px-3.5 py-2.5 text-sm text-pretty text-red-200",
          className
        )}
        {...props}
      />
    )
  }
)
Alert.displayName = "Alert"
