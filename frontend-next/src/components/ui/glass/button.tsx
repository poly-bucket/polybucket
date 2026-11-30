"use client"

import * as React from "react"
import {
  Button as BaseButton,
  type ButtonProps as BaseButtonProps,
} from "@/components/primitives/button"

export interface ButtonProps extends BaseButtonProps {}

/**
 * Glass UI Button - glassy actions, with a solid primary variant for the commit.
 */
export const Button = React.forwardRef<HTMLButtonElement, ButtonProps>(
  (props, ref) => {
    return <BaseButton ref={ref} {...props} />
  }
)
Button.displayName = "Button"
