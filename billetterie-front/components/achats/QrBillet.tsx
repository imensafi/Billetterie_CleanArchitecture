"use client"

import { useEffect, useState } from "react"
import { qrCodeUrl } from "@/lib/paiement-api"

// Seuls ces champs sont lus : ton type Achat existant convient dès qu'il contient statut, codeBillet, etc.
type AchatQr = {
  id: number
  statut: string
  codeBillet?: string | null
  reservationExpireLe?: string | null
  pointDeVenteNom?: string | null
  pointDeVenteAdresse?: string | null
}

/** Affiche le QR code d'un achat (billet payé, ou réservation à présenter au point de vente). */
export function QrBillet({ achat }: { achat: AchatQr }) {
  const [src, setSrc] = useState<string | null>(null)
  const [error, setError] = useState<string | null>(null)

  useEffect(() => {
    if (achat.statut === "Annule") return
    let url: string | null = null
    let cancelled = false
    qrCodeUrl(achat.id)
      .then((u) => { url = u; if (!cancelled) setSrc(u) })
      .catch((e) => !cancelled && setError((e as Error).message))
    return () => { cancelled = true; if (url) URL.revokeObjectURL(url) }
  }, [achat.id, achat.statut])

  if (achat.statut === "Annule") return <p className="text-sm text-muted-foreground">Billet annulé : plus de QR code.</p>
  if (error) return <p className="text-sm text-destructive">{error}</p>

  return (
    <div className="grid justify-items-center gap-2 text-center">
      {src ? <img src={src} alt="..." width={110} height={110} className="rounded-lg border bg-white p-2" /> : <div className="size-[220px] animate-pulse rounded-lg bg-muted" />}
      <p className="font-mono text-xs text-muted-foreground">{achat.codeBillet}</p>

      {achat.statut === "Reserve" && (
        <p className="text-sm">
          <strong>À payer au point de vente :</strong> {achat.pointDeVenteNom} ({achat.pointDeVenteAdresse}) avant le{" "}
          {achat.reservationExpireLe ? new Date(achat.reservationExpireLe).toLocaleString("fr-FR") : "—"}. Présentez ce QR code à l'agent.
        </p>
      )}
      {achat.statut === "Confirme" && <p className="text-sm">Billet payé. Présentez ce QR code à l'entrée.</p>}
      {achat.statut === "Utilise" && <p className="text-sm text-muted-foreground">Billet déjà utilisé.</p>}
    </div>
  )
}
