"use client"

import { useCallback, useState } from "react"
import { toast } from "sonner"
import { Label } from "@/components/ui/label"
import { ApiError, getErrorMessage, type FieldErrors } from "@/lib/api"
import { cn } from "@/lib/utils"

interface FormFieldProps {
  id: string
  label: string
  error?: string[]
  hint?: string
  children: React.ReactNode
  className?: string
}

export function FormField({ id, label, error, hint, children, className }: FormFieldProps) {
  return (
    <div className={cn("grid gap-1.5", className)}>
      <Label htmlFor={id}>{label}</Label>
      {children}
      {hint && !error?.length && <p className="text-xs text-muted-foreground">{hint}</p>}
      {error?.map((msg) => (
        <p key={msg} id={`${id}-error`} className="text-xs text-destructive" role="alert">
          {msg}
        </p>
      ))}
    </div>
  )
}

export function NativeSelect({ className, ...props }: React.ComponentProps<"select">) {
  return (
    <select
      className={cn(
        "h-8 w-full min-w-0 rounded-lg border border-input bg-background px-2.5 text-sm outline-none focus-visible:border-ring focus-visible:ring-3 focus-visible:ring-ring/50 disabled:opacity-50",
        className,
      )}
      {...props}
    />
  )
}

export function useFormErrors() {
  const [errors, setErrors] = useState<FieldErrors>({})

  const handleError = useCallback((error: unknown) => {
    if (error instanceof ApiError) {
      setErrors(error.fieldErrors)
    }
    toast.error(getErrorMessage(error))
  }, [])

  const reset = useCallback(() => setErrors({}), [])

  return { errors, setErrors, handleError, reset }
}
