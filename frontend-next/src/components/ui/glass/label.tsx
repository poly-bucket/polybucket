"use client"

import * as React from "react"
import { cn } from "@/lib/utils"

/**
 * Glass UI Label - associates a name with a control.
 */
export const Label = React.forwardRef<HTMLLabelElement, React.ComponentProps<"label">>(
  ({ className, ...props }, ref) => {
    return (
      <label
        ref={ref}
        className={cn("text-sm font-medium leading-none text-white", className)}
        {...props}
      />
    )
  }
)
Label.displayName = "Label"
