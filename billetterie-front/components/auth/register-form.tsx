"use client"

import { useState } from "react"
import Link from "next/link"
import { useRouter } from "next/navigation"
import { toast } from "sonner"
import { ArrowRight, Check, Circle, Loader2, Mail, Phone, User } from "lucide-react"
import { Button } from "@/components/ui/button"
import { AuthShell, IconInput, PasswordInput } from "@/components/auth/auth-shell"
import { FormField, useFormErrors } from "@/components/form-field"
import { redirectPathFor } from "@/components/auth/login-form"
import { api } from "@/lib/api"
import { useAuth } from "@/lib/auth-context"
import { cn } from "@/lib/utils"
import type { AuthResponse, RegisterRequest } from "@/lib/types"

const passwordRules = [
  { test: (p: string) => p.length >= 6, label: "6 caractères minimum" },
  { test: (p: string) => /[A-Z]/.test(p), label: "Une majuscule" },
  { test: (p: string) => /[a-z]/.test(p), label: "Une minuscule" },
  { test: (p: string) => /\d/.test(p), label: "Un chiffre" },
  { test: (p: string) => /[^A-Za-z0-9]/.test(p), label: "Un caractère spécial" },
]

/** Barre de force du mot de passe + liste des règles qui se cochent au fur et à mesure. */
function PasswordStrength({ password }: { password: string }) {
  const score = passwordRules.filter((rule) => rule.test(password)).length
  const level = score <= 2 ? { label: "Faible", color: "bg-rose-500" } : score <= 4 ? { label: "Moyen", color: "bg-amber-500" } : { label: "Fort", color: "bg-emerald-500" }

  return (
    <div className="grid gap-2" aria-label="Force du mot de passe">
      <div className="flex items-center gap-3">
        <div className="flex flex-1 gap-1" aria-hidden="true">
          {passwordRules.map((_, i) => (
            <span
              key={i}
              className={cn(
                "h-1.5 flex-1 rounded-full transition-colors duration-300",
                password && i < score ? level.color : "bg-muted",
              )}
            />
          ))}
        </div>
        <span className="w-12 text-right text-xs font-medium text-muted-foreground">{password ? level.label : ""}</span>
      </div>
      <ul className="grid grid-cols-2 gap-x-3 gap-y-1">
        {passwordRules.map((rule) => {
          const ok = rule.test(password)
          return (
            <li
              key={rule.label}
              className={cn(
                "flex items-center gap-1.5 text-xs transition-colors duration-200",
                ok ? "text-emerald-600" : "text-muted-foreground",
              )}
            >
              {ok ? <Check className="size-3.5" aria-hidden="true" /> : <Circle className="size-3" aria-hidden="true" />}
              {rule.label}
            </li>
          )
        })}
      </ul>
    </div>
  )
}

export function RegisterForm() {
  const router = useRouter()
  const { login } = useAuth()
  const { errors, handleError, reset } = useFormErrors()
  const [form, setForm] = useState<RegisterRequest>({
    nom: "",
    prenom: "",
    email: "",
    telephone: "",
    password: "",
  })
  const [loading, setLoading] = useState(false)

  function update<K extends keyof RegisterRequest>(key: K, value: RegisterRequest[K]) {
    setForm((f) => ({ ...f, [key]: value }))
  }

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()
    reset()
    setLoading(true)
    try {
      const body: RegisterRequest = {
        ...form,
        telephone: form.telephone?.trim() ? form.telephone.trim() : undefined,
      }
      const auth = await api<AuthResponse>("/api/auth/register", { method: "POST", body })
      login(auth)
      toast.success("Compte créé avec succès !")
      router.push(redirectPathFor(auth))
    } catch (error) {
      handleError(error)
    } finally {
      setLoading(false)
    }
  }

  return (
    <AuthShell
      panelTitle="Rejoignez la billetterie"
      panelText="Créez votre compte spectateur gratuitement et réservez vos billets en quelques clics."
      title="Créer un compte"
      subtitle="Quelques informations suffisent pour commencer."
    >
      <form onSubmit={handleSubmit} className="grid gap-4" noValidate>
        <div className="grid gap-4 sm:grid-cols-2">
          <FormField id="prenom" label="Prénom" error={errors.prenom}>
            <IconInput
              icon={User}
              id="prenom"
              autoComplete="given-name"
              value={form.prenom}
              onChange={(e) => update("prenom", e.target.value)}
              aria-invalid={!!errors.prenom}
            />
          </FormField>
          <FormField id="nom" label="Nom" error={errors.nom}>
            <IconInput
              icon={User}
              id="nom"
              autoComplete="family-name"
              value={form.nom}
              onChange={(e) => update("nom", e.target.value)}
              aria-invalid={!!errors.nom}
            />
          </FormField>
        </div>
        <FormField id="email" label="Adresse e-mail" error={errors.email}>
          <IconInput
            icon={Mail}
            id="email"
            type="email"
            autoComplete="email"
            placeholder="vous@exemple.com"
            value={form.email}
            onChange={(e) => update("email", e.target.value)}
            aria-invalid={!!errors.email}
          />
        </FormField>
        <FormField id="telephone" label="Téléphone (facultatif)" error={errors.telephone}>
          <IconInput
            icon={Phone}
            id="telephone"
            type="tel"
            autoComplete="tel"
            value={form.telephone ?? ""}
            onChange={(e) => update("telephone", e.target.value)}
            aria-invalid={!!errors.telephone}
          />
        </FormField>
        <FormField id="password" label="Mot de passe" error={errors.password}>
          <PasswordInput
            id="password"
            autoComplete="new-password"
            value={form.password}
            onChange={(e) => update("password", e.target.value)}
            aria-invalid={!!errors.password}
          />
        </FormField>
        <PasswordStrength password={form.password} />
        <Button
          type="submit"
          size="lg"
          disabled={loading}
          className="group/btn mt-2 h-10 w-full transition-all duration-300 hover:shadow-lg hover:shadow-primary/30"
        >
          {loading ? (
            <>
              <Loader2 className="animate-spin" aria-hidden="true" />
              Création...
            </>
          ) : (
            <>
              Créer mon compte
              <ArrowRight
                className="transition-transform duration-300 group-hover/btn:translate-x-1 motion-reduce:transition-none"
                aria-hidden="true"
              />
            </>
          )}
        </Button>
        <p className="text-center text-sm text-muted-foreground">
          Déjà inscrit ?{" "}
          <Link href="/login" className="font-semibold text-primary underline-offset-4 hover:underline">
            Connectez-vous
          </Link>
        </p>
      </form>
    </AuthShell>
  )
}