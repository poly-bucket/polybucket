"use client"

import * as React from "react"
import {
  InputOTP as BaseInputOTP,
  InputOTPGroup as BaseInputOTPGroup,
  InputOTPSeparator,
  InputOTPSlot as BaseInputOTPSlot,
  type InputOTPProps as BaseInputOTPProps,
  type InputOTPSlotProps as BaseInputOTPSlotProps,
} from "@/components/ui/input-otp"
import { cn } from "@/lib/utils"

export type InputOTPProps = BaseInputOTPProps & {
  glow?: boolean
}

export interface InputOTPGroupProps extends React.ComponentProps<typeof BaseInputOTPGroup> {
  glow?: boolean
}

export interface InputOTPSlotProps extends BaseInputOTPSlotProps {
  glow?: boolean
}

/**
 * Glass UI Input OTP - one-time code entry with glassy slots.
 */
export const InputOTP = React.forwardRef<
  React.ElementRef<typeof BaseInputOTP>,
  InputOTPProps
>(({ containerClassName, glow = false, ...props }, ref) => {
  return (
    <BaseInputOTP
      ref={ref}
      containerClassName={cn(
        glow && "shadow-[0_0_0_1px_rgba(255,255,255,0.35),0_0_28px_-4px_rgba(255,255,255,0.45)]",
        containerClassName
      )}
      {...props}
    />
  )
})
InputOTP.displayName = "InputOTP"

export const InputOTPGroup = React.forwardRef<HTMLDivElement, InputOTPGroupProps>(
  ({ className, glow = false, ...props }, ref) => {
    return (
      <BaseInputOTPGroup
        ref={ref}
        className={cn(
          glow && "shadow-[0_0_0_1px_rgba(255,255,255,0.35),0_0_28px_-4px_rgba(255,255,255,0.45)]",
          className
        )}
        {...props}
      />
    )
  }
)
InputOTPGroup.displayName = "InputOTPGroup"

export const InputOTPSlot = React.forwardRef<HTMLDivElement, InputOTPSlotProps>(
  ({ className, glow = false, ...props }, ref) => {
    return (
      <BaseInputOTPSlot
        ref={ref}
        className={cn(glow && "ring-1 ring-white/40", className)}
        {...props}
      />
    )
  }
)
InputOTPSlot.displayName = "InputOTPSlot"

export { InputOTPSeparator }
