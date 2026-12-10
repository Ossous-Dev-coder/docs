import { cva } from 'class-variance-authority'
import { clsx } from 'clsx'
import type { ComponentPropsWithoutRef } from 'react'
import { twMerge } from 'tailwind-merge'

const buttonClasses = cva(
  'inline-flex min-h-12 items-center justify-center gap-2 rounded-full px-5 py-2 font-semibold transition-colors disabled:cursor-wait disabled:opacity-65',
  {
    variants: {
      variant: {
        filled: 'bg-primary text-white hover:bg-primary-hover',
        tonal: 'bg-tonal text-on-tonal hover:bg-tonal-hover',
      },
    },
    defaultVariants: { variant: 'filled' },
  },
)

type ButtonProps = ComponentPropsWithoutRef<'button'> & { variant?: 'filled' | 'tonal' }

export function Button({ className, variant, type = 'button', ...props }: ButtonProps) {
  return <button {...props} type={type} className={twMerge(clsx(buttonClasses({ variant }), className))} />
}
