"use client"

import { useState } from "react"
import { confirmerPaiement, scannerBillet, type AchatPaiement } from "@/lib/paiement-api"

/** Page admin : l'agent saisit (ou colle) le contenu du QR code, puis encaisse une réservation ou valide l'entrée. */
export function ControleBillets() {
  const [code, setCode] = useState("")
  const [resultat, setResultat] = useState<AchatPaiement | null>(null)
  const [message, setMessage] = useState<{ ok: boolean; texte: string } | null>(null)

  async function agir(action: "encaisser" | "entree") {
    setMessage(null); setResultat(null)
    try {
      const achat = action === "encaisser" ? await confirmerPaiement(code) : await scannerBillet(code)
      setResultat(achat)
      setMessage({ ok: true, texte: action === "encaisser" ? "Paiement encaissé." : "Entrée validée." })
    } catch (e) {
      setMessage({ ok: false, texte: (e as Error).message })
    }
  }

  return (
    <div className="grid max-w-md gap-3">
      <input
        value={code} onChange={(e) => setCode(e.target.value)}
        placeholder="BILLETTERIE:TKT-…  (contenu du QR code)"
        className="rounded-md border px-3 py-2 font-mono text-sm"
      />
      <div className="flex gap-2">
        <button type="button" disabled={!code} onClick={() => agir("encaisser")} className="rounded-md bg-primary px-3 py-2 text-sm text-primary-foreground disabled:opacity-50">Encaisser (point de vente)</button>
        <button type="button" disabled={!code} onClick={() => agir("entree")} className="rounded-md border px-3 py-2 text-sm disabled:opacity-50">Valider l'entrée</button>
      </div>
      {message && <p role="alert" className={message.ok ? "text-sm text-green-700" : "text-sm text-destructive"}>{message.texte}</p>}
      {resultat && (
        <p className="text-sm text-muted-foreground">
          {resultat.evenementTitre} · {resultat.quantite} billet(s) · {resultat.typeBilletLibelle} · statut : {resultat.statut}
        </p>
      )}
    </div>
  )
}
