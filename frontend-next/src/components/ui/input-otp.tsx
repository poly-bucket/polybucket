"use client"

import * as React from "react"
import { OTPInput, OTPInputContext } from "input-otp"
import { Dot } from "lucide-react"

import { cn } from "@/lib/utils"

type OTPInputProps = React.ComponentPropsWithoutRef<typeof OTPInput>

export type InputOTPProps = Omit<OTPInputProps, "render" | "children"> & {
  children?: React.ReactNode
  variant?: "glass" | "default"
}

const InputOTPVariantContext = React.createContext<"glass" | "default">("glass")

const InputOTP = React.forwardRef<React.ElementRef<typeof OTPInput>, InputOTPProps>(
  ({ className, containerClassName, children, maxLength, variant = "glass", ...props }, ref) => {
    return (
      <InputOTPVariantContext.Provider value={variant}>
        <OTPInput
          ref={ref}
          maxLength={maxLength}
          containerClassName={cn(
            "flex items-center gap-1.5 has-[:disabled]:opacity-50 sm:gap-2",
            containerClassName
          )}
          className={cn("disabled:cursor-not-allowed", className)}
          {...props}
        >
          {children ?? (
            <InputOTPGroup>
              {Array.from({ length: maxLength }, (_, index) => (
                <InputOTPSlot key={index} index={index} />
              ))}
            </InputOTPGroup>
          )}
        </OTPInput>
      </InputOTPVariantContext.Provider>
    )
  }
)
InputOTP.displayName = "InputOTP"

const InputOTPGroup = React.forwardRef<HTMLDivElement, React.ComponentPropsWithoutRef<"div">>(
  ({ className, ...props }, ref) => {
    return <div ref={ref} className={cn("flex items-center gap-1.5 sm:gap-2", className)} {...props} />
  }
)
InputOTPGroup.displayName = "InputOTPGroup"

export interface InputOTPSlotProps extends React.ComponentPropsWithoutRef<"div"> {
  index: number
  invalid?: boolean
}

const InputOTPSlot = React.forwardRef<HTMLDivElement, InputOTPSlotProps>(
  ({ index, invalid = false, className, ...props }, ref) => {
    const variant = React.useContext(InputOTPVariantContext)
    const { slots } = React.useContext(OTPInputContext)
    const slot = slots[index]
    const char = slot?.char ?? null
    const isActive = slot?.isActive ?? false
    const hasFakeCaret = slot?.hasFakeCaret ?? false

    return (
      <div
        ref={ref}
        data-slot="input-otp-slot"
        data-active={isActive}
        data-filled={char !== null}
        className={cn(
          "relative flex h-11 w-9 items-center justify-center rounded-lg border font-mono text-lg tabular-nums text-white sm:h-12 sm:w-11 sm:text-xl",
          "transition-[border-color,box-shadow,background-color] duration-150",
          variant === "glass"
            ? "border-white/15 bg-white/[0.06] shadow-[inset_0_1px_0_rgb(255_255_255/0.08)] backdrop-blur-md backdrop-saturate-150"
            : "border-input bg-transparent",
          char !== null && "border-white/30",
          isActive && "z-10 border-primary ring-[3px] ring-primary/30",
          invalid && "border-red-400/70 ring-red-400/20",
          className
        )}
        {...props}
      >
        {char ?? (!isActive && <span className="size-1 rounded-full bg-white/25" aria-hidden />)}
        {hasFakeCaret && (
          <div className="pointer-events-none absolute inset-0 flex items-center justify-center">
            <div className="h-6 w-px bg-white motion-safe:animate-pulse" />
          </div>
        )}
      </div>
    )
  }
)
InputOTPSlot.displayName = "InputOTPSlot"

const InputOTPSeparator = React.forwardRef<HTMLDivElement, React.ComponentPropsWithoutRef<"div">>(
  ({ className, ...props }, ref) => (
    <div
      ref={ref}
      role="separator"
      aria-orientation="vertical"
      className={cn("text-white/30", className)}
      {...props}
    >
      <Dot className="size-4 sm:size-5" />
    </div>
  )
)
InputOTPSeparator.displayName = "InputOTPSeparator"

export { InputOTP, InputOTPGroup, InputOTPSlot, InputOTPSeparator }
