"use client"

import * as React from "react"
import { Input as BaseInput, type InputProps as BaseInputProps } from "@/components/primitives/input"
import { cn } from "@/lib/utils"

export interface InputProps extends BaseInputProps {}

/**
 * Glass UI Input - text field with a glassy surface.
 */
export const Input = React.forwardRef<HTMLInputElement, InputProps>(
  ({ className, variant = "glass", ...props }, ref) => {
    return (
      <BaseInput
        ref={ref}
        variant={variant}
        className={cn(
          "text-white placeholder:text-white/45 focus-visible:scale-100",
          className
        )}
        {...props}
      />
    )
  }
)
Input.displayName = "Input"
