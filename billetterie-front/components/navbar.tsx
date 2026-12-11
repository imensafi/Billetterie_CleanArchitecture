"use client"

import { useEffect, useLayoutEffect, useRef, useState } from "react"
import Link from "next/link"
import { usePathname, useRouter } from "next/navigation"
import {
  CalendarDays,
  ChevronDown,
  LogIn,
  LogOut,
  MapPin,
  Menu,
  Settings2,
  Shield,
  Ticket,
  TrendingUp,
  UserPlus,
  X,
  Mic,
} from "lucide-react"
import { ButtonLink } from "@/components/button-link"
import { Button } from "@/components/ui/button"
import {
  DropdownMenu,
  DropdownMenuContent,
  DropdownMenuItem,
  DropdownMenuSeparator,
  DropdownMenuTrigger,
} from "@/components/ui/dropdown-menu"
import { useAuth } from "@/lib/auth-context"
import { cn } from "@/lib/utils"

const adminLinks = [
  { href: "/admin/evenements", label: "Événements", description: "Créer et modifier les événements", icon: CalendarDays },
  { href: "/admin/lieux", label: "Lieux", description: "Salles, adresses et capacités", icon: MapPin },
    { href: "/admin/artistes", label: "Artistes", description: "Chanteurs et leurs photos", icon: Mic },
  { href: "/admin/roles", label: "Rôles", description: "Utilisateurs et droits d'accès", icon: Shield },
  { href: "/admin/statistiques", label: "Statistiques", description: "Recettes et taux de remplissage", icon: TrendingUp },
]

function initials(fullName: string) {
  const parts = fullName.trim().split(/\s+/).filter(Boolean)
  return (parts[0]?.[0] ?? "?").concat(parts[1]?.[0] ?? "").toUpperCase()
}

function isActivePath(pathname: string, href: string) {
  return pathname === href || pathname.startsWith(`${href}/`)
}

/** Contenu d'une entrée du menu principal : pastille au survol, icône animée. */
function NavItemContent({ icon: Icon, children }: { icon: React.ElementType; children: React.ReactNode }) {
  return (
    <span className="flex items-center gap-2 rounded-lg px-3 py-2 text-sm font-medium text-muted-foreground transition-colors duration-200 group-hover:bg-primary/10 group-hover:text-primary group-data-[active=true]:text-primary">
      <Icon
        className="size-4 transition-transform duration-300 group-hover:scale-110 group-hover:-rotate-6 motion-reduce:transition-none"
        aria-hidden="true"
      />
      {children}
    </span>
  )
}

function NavLink({ href, icon, children }: { href: string; icon: React.ElementType; children: React.ReactNode }) {
  const active = isActivePath(usePathname(), href)
  return (
    <Link
      href={href}
      data-active={active}
      aria-current={active ? "page" : undefined}
      className="group relative flex h-full items-center px-1 outline-none focus-visible:[&>span]:ring-2 focus-visible:[&>span]:ring-ring"
    >
      <NavItemContent icon={icon}>{children}</NavItemContent>
    </Link>
  )
}

function MobileLink({ href, icon: Icon, children }: { href: string; icon: React.ElementType; children: React.ReactNode }) {
  const active = isActivePath(usePathname(), href)
  return (
    <Link
      href={href}
      aria-current={active ? "page" : undefined}
      className={cn(
        "flex items-center gap-3 rounded-lg border-l-2 px-3 py-2.5 text-sm font-medium transition-all duration-200",
        active
          ? "border-primary bg-primary/10 text-primary"
          : "border-transparent text-foreground hover:translate-x-1 hover:bg-muted",
      )}
    >
      <Icon className="size-4" aria-hidden="true" />
      {children}
    </Link>
  )
}

function MenuEntry({
  icon: Icon,
  label,
  description,
  onClick,
}: {
  icon: React.ElementType
  label: string
  description?: string
  onClick: () => void
}) {
  return (
    <DropdownMenuItem className="gap-3 rounded-lg px-2 py-2" onClick={onClick}>
      <span className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-primary/10 text-primary">
        <Icon className="size-4" aria-hidden="true" />
      </span>
      <span className="grid leading-tight">
        <span className="text-sm font-medium">{label}</span>
        {description && <span className="text-xs text-muted-foreground">{description}</span>}
      </span>
    </DropdownMenuItem>
  )
}

export function Navbar() {
  const { user, ready, isAdmin, isSpectateur, logout } = useAuth()
  const router = useRouter()
  const pathname = usePathname()
  const [mobileOpen, setMobileOpen] = useState(false)
  const [scrolled, setScrolled] = useState(false)

  // Indicateur animé qui glisse sous l'onglet actif
  const navRef = useRef<HTMLElement>(null)
  const [indicator, setIndicator] = useState<{ left: number; width: number } | null>(null)
  const [animateIndicator, setAnimateIndicator] = useState(false)

  useLayoutEffect(() => {
    const nav = navRef.current
    if (!nav) return

    function measure() {
      const active = nav?.querySelector<HTMLElement>('[data-active="true"]')
      setIndicator(active ? { left: active.offsetLeft + 16, width: Math.max(active.offsetWidth - 32, 0) } : null)
    }

    measure()
    const observer = new ResizeObserver(measure)
    observer.observe(nav)
    window.addEventListener("resize", measure)
    return () => {
      observer.disconnect()
      window.removeEventListener("resize", measure)
    }
  }, [pathname, isAdmin, isSpectateur, ready])

  // Pas d'animation au tout premier affichage (l'indicateur apparaît directement à sa place)
  useEffect(() => {
    const id = requestAnimationFrame(() => setAnimateIndicator(true))
    return () => cancelAnimationFrame(id)
  }, [])

  // La barre devient plus opaque, avec une ombre, dès que la page défile
  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 8)
    onScroll()
    window.addEventListener("scroll", onScroll, { passive: true })
    return () => window.removeEventListener("scroll", onScroll)
  }, [])

  // Ferme le menu mobile à chaque changement de page
  useEffect(() => {
    setMobileOpen(false)
  }, [pathname])

  function handleLogout() {
    logout()
    setMobileOpen(false)
    router.push("/login")
  }

  const adminActive = pathname.startsWith("/admin")

  return (
    <header
      className={cn(
        "fixed inset-x-0 top-0 z-50 border-b backdrop-blur-md transition-all duration-300",
        scrolled ? "border-border bg-background/90 shadow-md" : "border-transparent bg-background/60 shadow-none",
      )}
    >
      <div
        className={cn(
          "mx-auto flex max-w-6xl items-center gap-4 px-4 transition-[height] duration-300",
          scrolled ? "h-14" : "h-16",
        )}
      >
        {/* Logo */}
        <Link href="/evenements" className="group flex shrink-0 items-center gap-2.5 outline-none">
          <span className="flex size-9 items-center justify-center rounded-xl bg-gradient-to-br from-primary to-fuchsia-500 text-primary-foreground shadow-sm transition-transform duration-300 group-hover:rotate-6 group-hover:scale-105 motion-reduce:transition-none">
            <Ticket className="size-4.5" aria-hidden="true" />
          </span>
          <span className="text-lg font-bold tracking-tight transition-colors group-hover:text-primary">Billetterie</span>
        </Link>

        {/* Navigation principale (ordinateur) */}
        <nav ref={navRef} aria-label="Navigation principale" className="relative ml-4 hidden h-full items-center md:flex">
          <NavLink href="/evenements" icon={CalendarDays}>
            Événements
          </NavLink>
          {isSpectateur && (
            <NavLink href="/mes-billets" icon={Ticket}>
              Mes billets
            </NavLink>
          )}
          {isAdmin && (
            <DropdownMenu>
              <DropdownMenuTrigger
                data-active={adminActive}
                className="group relative flex h-full items-center px-1 outline-none focus-visible:[&>span]:ring-2 focus-visible:[&>span]:ring-ring"
              >
                <NavItemContent icon={Settings2}>
                  Administration
                  <ChevronDown className="size-3.5 transition-transform duration-300 group-data-[popup-open]:rotate-180" aria-hidden="true" />
                </NavItemContent>
              </DropdownMenuTrigger>
              <DropdownMenuContent align="start" sideOffset={10} className="w-72 rounded-xl p-1.5">
                {adminLinks.map((link) => (
                  <MenuEntry
                    key={link.href}
                    icon={link.icon}
                    label={link.label}
                    description={link.description}
                    onClick={() => router.push(link.href)}
                  />
                ))}
              </DropdownMenuContent>
            </DropdownMenu>
          )}

          {/* Trait animé sous l'onglet actif */}
          <span
            aria-hidden="true"
            className={cn(
              "pointer-events-none absolute bottom-0 h-0.5 rounded-full bg-gradient-to-r from-primary to-fuchsia-500",
              animateIndicator && "transition-[left,width,opacity] duration-300 ease-out motion-reduce:transition-none",
            )}
            style={{
              left: indicator?.left ?? 0,
              width: indicator?.width ?? 0,
              opacity: indicator ? 1 : 0,
            }}
          />
        </nav>

        {/* Compte utilisateur */}
        <div className="ml-auto flex items-center gap-2">
          {!ready ? null : user ? (
            <DropdownMenu>
              <DropdownMenuTrigger className="group/user flex items-center gap-2.5 rounded-full bg-card/80 py-1 pr-3 pl-1 text-sm shadow-sm ring-1 ring-border outline-none transition-all duration-200 hover:shadow-md hover:ring-primary/40 focus-visible:ring-2 focus-visible:ring-ring data-[popup-open]:ring-primary/50">
                <span className="relative flex size-8 items-center justify-center rounded-full bg-gradient-to-br from-primary to-fuchsia-500 text-xs font-semibold text-primary-foreground">
                  {initials(user.nomComplet)}
                  <span className="absolute -right-0.5 -bottom-0.5 size-2.5 rounded-full bg-emerald-500 ring-2 ring-card" />
                </span>
                <span className="hidden flex-col items-start leading-tight sm:flex">
                  <span className="max-w-32 truncate text-sm font-semibold">{user.nomComplet}</span>
                  <span className="text-[11px] text-muted-foreground">{isAdmin ? "Administrateur" : "Spectateur"}</span>
                </span>
                <ChevronDown
                  className="size-3.5 text-muted-foreground transition-transform duration-300 group-data-[popup-open]/user:rotate-180"
                  aria-hidden="true"
                />
              </DropdownMenuTrigger>
              <DropdownMenuContent align="end" sideOffset={10} className="w-72 overflow-hidden rounded-xl p-0">
                <div className="bg-gradient-to-br from-violet-700 via-primary to-fuchsia-600 p-4 text-primary-foreground">
                  <div className="flex items-center gap-3">
                    <span className="flex size-11 shrink-0 items-center justify-center rounded-full bg-white/20 text-sm font-bold ring-2 ring-white/40">
                      {initials(user.nomComplet)}
                    </span>
                    <div className="min-w-0">
                      <p className="truncate font-semibold">{user.nomComplet}</p>
                      <p className="truncate text-xs text-primary-foreground/80">{user.email}</p>
                    </div>
                  </div>
                  <div className="mt-3 flex flex-wrap gap-1.5">
                    {user.roles.map((r) => (
                      <span key={r} className="rounded-full bg-white/20 px-2.5 py-0.5 text-[10px] font-semibold ring-1 ring-white/30">
                        {r}
                      </span>
                    ))}
                  </div>
                </div>
                <div className="p-1.5">
                  {isSpectateur && (
                    <MenuEntry
                      icon={Ticket}
                      label="Mes billets"
                      description="Vos achats et annulations"
                      onClick={() => router.push("/mes-billets")}
                    />
                  )}
                  {isAdmin && (
                    <MenuEntry
                      icon={Settings2}
                      label="Administration"
                      description="Gérer les événements"
                      onClick={() => router.push("/admin/evenements")}
                    />
                  )}
                  <DropdownMenuSeparator />
                  <DropdownMenuItem variant="destructive" className="gap-3 rounded-lg px-2 py-2" onClick={handleLogout}>
                    <span className="flex size-9 shrink-0 items-center justify-center rounded-lg bg-destructive/10">
                      <LogOut className="size-4" aria-hidden="true" />
                    </span>
                    <span className="text-sm font-medium">Déconnexion</span>
                  </DropdownMenuItem>
                </div>
              </DropdownMenuContent>
            </DropdownMenu>
          ) : (
            <div className="hidden items-center gap-2 sm:flex">
              <ButtonLink href="/login" variant="ghost" size="sm" className="transition-colors duration-200">
                <LogIn aria-hidden="true" />
                Connexion
              </ButtonLink>
              <ButtonLink
                href="/register"
                size="sm"
                className="transition-all duration-200 hover:-translate-y-0.5 hover:shadow-md hover:shadow-primary/30 motion-reduce:hover:translate-y-0"
              >
                <UserPlus aria-hidden="true" />
                Inscription
              </ButtonLink>
            </div>
          )}

          {/* Bouton du menu (mobile) */}
          <Button
            variant="outline"
            size="icon"
            className="md:hidden"
            onClick={() => setMobileOpen((o) => !o)}
            aria-label={mobileOpen ? "Fermer le menu" : "Ouvrir le menu"}
            aria-expanded={mobileOpen}
          >
            {mobileOpen ? <X aria-hidden="true" /> : <Menu aria-hidden="true" />}
          </Button>
        </div>
      </div>

      {/* Menu mobile */}
      {mobileOpen && (
        <nav
          aria-label="Navigation mobile"
          className="animate-in border-t bg-background duration-200 fade-in slide-in-from-top-2 motion-reduce:animate-none md:hidden"
        >
          <div className="mx-auto grid max-w-6xl gap-1 px-4 py-3">
            <MobileLink href="/evenements" icon={CalendarDays}>
              Événements
            </MobileLink>
            {isSpectateur && (
              <MobileLink href="/mes-billets" icon={Ticket}>
                Mes billets
              </MobileLink>
            )}
            {isAdmin && (
              <>
                <p className="mt-2 px-3 text-xs font-semibold tracking-wide text-muted-foreground uppercase">
                  Administration
                </p>
                {adminLinks.map((link) => (
                  <MobileLink key={link.href} href={link.href} icon={link.icon}>
                    {link.label}
                  </MobileLink>
                ))}
              </>
            )}
            <div className="mt-2 border-t pt-3">
              {user ? (
                <Button variant="outline" className="w-full" onClick={handleLogout}>
                  <LogOut aria-hidden="true" />
                  Déconnexion
                </Button>
              ) : (
                <div className="grid grid-cols-2 gap-2">
                  <ButtonLink href="/login" variant="outline">
                    <LogIn aria-hidden="true" />
                    Connexion
                  </ButtonLink>
                  <ButtonLink href="/register">
                    <UserPlus aria-hidden="true" />
                    Inscription
                  </ButtonLink>
                </div>
              )}
            </div>
          </div>
        </nav>
      )}
    </header>
  )
}