
"use client"

import { useState } from "react"
import Link from "next/link"
import { useRouter, useSearchParams } from "next/navigation"
import { toast } from "sonner"
import { ArrowRight, Loader2, Mail } from "lucide-react"

import { Button } from "@/components/ui/button"
import {
  AuthShell,
  IconInput,
  PasswordInput,
} from "@/components/auth/auth-shell"
import { FormField, useFormErrors } from "@/components/form-field"

import { api } from "@/lib/api"
import { useAuth } from "@/lib/auth-context"

import type { AuthResponse, LoginRequest } from "@/lib/types"

// ==========================================
// 1. REDIRECTION SELON LE ROLE
// ==========================================

export function redirectPathFor(
  auth: AuthResponse,
  requested?: string | null
) {
  const isAdmin = auth.roles?.includes("Admin") ?? false
  const isSpectateur = auth.roles?.includes("Spectateur") ?? false

  // Vérifier si une URL de redirection est demandée
  if (
    requested &&
    requested.startsWith("/") &&
    !requested.startsWith("//")
  ) {
    // ADMIN : interdiction d'accéder aux billets du spectateur
    if (
      isAdmin &&
      (
        requested === "/mes-billets" ||
        requested.startsWith("/mes-billets/")
      )
    ) {
      return "/admin/evenements"
    }

    // SPECTATEUR : interdiction d'accéder à l'administration
    if (
      !isAdmin &&
      (
        requested === "/admin" ||
        requested.startsWith("/admin/")
      )
    ) {
      return "/evenements"
    }

    if (
      (requested === "/mes-billets" || requested.startsWith("/mes-billets/")) &&
      !isSpectateur
    ) {
      return isAdmin ? "/admin/evenements" : "/evenements"
    }

    return requested
  }

  // Redirection par défaut
  if (isAdmin) {
    return "/admin/evenements"
  }

  return "/evenements"
}

// ==========================================
// 2. FORMULAIRE DE CONNEXION
// ==========================================

export function LoginForm() {
  const router = useRouter()
  const searchParams = useSearchParams()

  const { login } = useAuth()
  const { errors, handleError, reset } = useFormErrors()

  const [form, setForm] = useState<LoginRequest>({
    email: "",
    password: "",
  })

  const [loading, setLoading] = useState(false)

  // ========================================
  // 3. CONNEXION
  // ========================================

  async function handleSubmit(e: React.FormEvent) {
    e.preventDefault()

    reset()
    setLoading(true)

    try {
      // Appel de l'API ASP.NET Core
      const auth = await api<AuthResponse>(
        "/api/auth/login",
        {
          method: "POST",
          body: form,
        }
      )

      // Vérifier les informations reçues
      console.log("Utilisateur :", auth.nomComplet)
      console.log("Rôles :", auth.roles)

      // Vérifier que le rôle est reconnu
      if (
        !auth.roles?.includes("Admin") &&
        !auth.roles?.includes("Spectateur")
      ) {
        throw new Error(
          "Votre compte ne possède pas de rôle reconnu."
        )
      }

      // Enregistrer la session
      login(auth)

      // Calculer la destination selon le rôle
      const redirect = redirectPathFor(
        auth,
        searchParams.get("redirect")
      )

      // Message de bienvenue
      toast.success(`Bienvenue, ${auth.nomComplet} !`)

      // Redirection
      router.replace(redirect)

      router.refresh()

    } catch (error) {
      console.error("Erreur de connexion :", error)
      handleError(error)

    } finally {
      setLoading(false)
    }
  }

  // ========================================
  // 4. INTERFACE
  // ========================================

  return (
    <AuthShell
      panelTitle="Content de vous revoir !"
      panelText="Connectez-vous pour retrouver vos billets et réserver vos prochains événements."
      title="Connexion"
      subtitle="Connectez-vous pour accéder à votre espace."
    >
      <form
        onSubmit={handleSubmit}
        className="grid gap-4"
        noValidate
      >
        {/* EMAIL */}
        <FormField
          id="email"
          label="Adresse e-mail"
          error={errors.email}
        >
          <IconInput
            icon={Mail}
            id="email"
            type="email"
            autoComplete="email"
            placeholder="vous@exemple.com"
            required
            value={form.email}
            onChange={(e) =>
              setForm({
                ...form,
                email: e.target.value,
              })
            }
            aria-invalid={!!errors.email}
          />
        </FormField>

        {/* MOT DE PASSE */}
        <FormField
          id="password"
          label="Mot de passe"
          error={errors.password}
        >
          <PasswordInput
            id="password"
            autoComplete="current-password"
            placeholder="Votre mot de passe"
            required
            value={form.password}
            onChange={(e) =>
              setForm({
                ...form,
                password: e.target.value,
              })
            }
            aria-invalid={!!errors.password}
          />
        </FormField>

        {/* BOUTON CONNEXION */}
        <Button
          type="submit"
          size="lg"
          disabled={loading}
          className="group/btn mt-2 h-10 w-full transition-all duration-300 hover:shadow-lg hover:shadow-primary/30"
        >
          {loading ? (
            <>
              <Loader2
                className="animate-spin"
                aria-hidden="true"
              />
              Connexion...
            </>
          ) : (
            <>
              Se connecter
              <ArrowRight
                className="transition-transform duration-300 group-hover/btn:translate-x-1 motion-reduce:transition-none"
                aria-hidden="true"
              />
            </>
          )}
        </Button>

        {/* INSCRIPTION */}
        <p className="text-center text-sm text-muted-foreground">
          Pas encore de compte ?{" "}
          <Link
            href="/register"
            className="font-semibold text-primary underline-offset-4 hover:underline"
          >
            Inscrivez-vous
          </Link>
        </p>
      </form>
    </AuthShell>
  )
}
