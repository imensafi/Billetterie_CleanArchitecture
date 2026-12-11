"use client"

import { useState } from "react"
import { 
  CreditCard, Smartphone, MapPin, ChevronLeft, Loader2, 
  ShieldCheck, Lock
} from "lucide-react"
import {
  acheter, type Achat, type ModePaiement
} from "@/lib/billetterie-client"
import { Button } from "@/components/ui/button"
import { PointVenteSelector } from "./PointVenteSelector"

export function PaiementBillet({
  typeBilletId, 
  quantite, 
  libelle,
  totalFormate, 
  onSuccess
}: { 
  typeBilletId: number; 
  quantite: number; 
  libelle: string;
  totalFormate?: string;
  onSuccess: (achat: Achat) => void;
}) {
  const [step, setStep] = useState<"menu" | "carte" | "mobile" | "point-de-vente">("menu")
  
  // États globaux
  const [pointId, setPointId] = useState<number | null>(null)
  const [busy, setBusy] = useState(false)
  const [error, setError] = useState<string | null>(null)

  // États formulaire Carte
  const [cardNumber, setCardNumber] = useState("")
  const [expiry, setExpiry] = useState("")
  const [cvc, setCvc] = useState("")

  function handleCardNumberChange(e: React.ChangeEvent<HTMLInputElement>) {
    let value = e.target.value.replace(/\D/g, "")
    if (value.length > 16) value = value.slice(0, 16)
    setCardNumber(value.replace(/(\d{4})(?=\d)/g, "$1 "))
  }

  function handleExpiryChange(e: React.ChangeEvent<HTMLInputElement>) {
    let value = e.target.value.replace(/\D/g, "")
    if (value.length > 4) value = value.slice(0, 4)
    if (value.length >= 3) value = value.slice(0, 2) + "/" + value.slice(2)
    setExpiry(value)
  }

  async function payer(mode: ModePaiement) {
    setBusy(true)
    setError(null)
    try {
      const achat = await acheter(
        typeBilletId, 
        quantite, 
        mode, 
        mode === "PointDeVente" ? (pointId ?? undefined) : undefined
      )
      onSuccess(achat)
    } catch (e) {
      setError((e as Error).message)
    } finally { 
      setBusy(false) 
    }
  }

  // --- ÉTAPE 1 : MENU PRINCIPAL ---
  if (step === "menu") {
    return (
      <div className="grid gap-4 py-2">
        {/* Récapitulatif de la commande */}
        <div className="bg-slate-50 rounded-xl p-4 border flex justify-between items-center">
          <div>
            <p className="text-sm font-medium text-slate-500">Votre commande</p>
            <p className="font-bold text-slate-900">{quantite} × {libelle}</p>
          </div>
          <div className="text-right">
            <p className="text-sm font-medium text-slate-500">Total</p>
            <p className="text-xl font-black text-indigo-600">{totalFormate}</p>
          </div>
        </div>

        <div className="grid gap-3 mt-1">
          {/* Paiement en ligne */}
          <h4 className="text-sm font-semibold text-slate-900 px-1">Paiement immédiat</h4>
          
          <button onClick={() => setStep("carte")} className="group relative flex items-center gap-4 p-4 bg-white border-2 border-slate-100 rounded-xl hover:border-indigo-600 hover:shadow-lg transition-all text-left">
            <div className="bg-indigo-50 p-2.5 rounded-lg text-indigo-600 group-hover:bg-indigo-600 group-hover:text-white transition-colors">
              <CreditCard size={22} />
            </div>
            <div className="flex-1">
              <p className="font-bold text-slate-900">Carte bancaire</p>
              <p className="text-xs text-slate-500">Visa, Mastercard, e-Dinar</p>
            </div>
          </button>

          <button onClick={() => setStep("mobile")} className="group relative flex items-center gap-4 p-4 bg-white border-2 border-slate-100 rounded-xl hover:border-indigo-600 hover:shadow-lg transition-all text-left">
            <div className="bg-indigo-50 p-2.5 rounded-lg text-indigo-600 group-hover:bg-indigo-600 group-hover:text-white transition-colors">
              <Smartphone size={22} />
            </div>
            <div className="flex-1">
              <p className="font-bold text-slate-900">Portefeuille mobile</p>
              <p className="text-xs text-slate-500">D17, Flouci, etc.</p>
            </div>
          </button>

          <div className="relative py-2">
            <div className="absolute inset-0 flex items-center"><span className="w-full border-t border-slate-200" /></div>
            <div className="relative flex justify-center text-xs uppercase"><span className="bg-white px-2 text-slate-400 font-medium">Ou</span></div>
          </div>

          {/* Réservation sur place */}
          <button onClick={() => setStep("point-de-vente")} className="group relative flex items-center gap-4 p-4 bg-slate-50 border border-slate-200 rounded-xl hover:border-slate-300 hover:bg-slate-100 transition-all text-left">
            <div className="bg-white p-2.5 rounded-lg text-slate-600 shadow-sm">
              <MapPin size={22} />
            </div>
            <div className="flex-1">
              <p className="font-bold text-slate-900">Réserver et payer sur place</p>
              <p className="text-xs text-slate-500">Bloquez votre place, payez plus tard</p>
            </div>
          </button>
        </div>
      </div>
    )
  }

  // --- ÉTAPE 2 : SOUS-MENUS (Carte, Mobile, Point de vente) ---
  return (
    <div className="flex flex-col h-full py-2 animate-in fade-in slide-in-from-right-4 duration-300">
      
      {/* En-tête avec bouton retour */}
      <div className="flex items-center gap-3 mb-4 shrink-0">
        <button onClick={() => { setStep("menu"); setError(null); }} className="p-2 hover:bg-slate-100 rounded-full transition-colors border">
          <ChevronLeft size={18} className="text-slate-600" />
        </button>
        <div>
          <h3 className="font-bold text-slate-900 text-lg">
            {step === "point-de-vente" ? "Points de vente à proximité" : step === "carte" ? "Paiement sécurisé" : "Portefeuille mobile"}
          </h3>
          <p className="text-xs text-slate-500">Total : <span className="font-semibold text-slate-900">{totalFormate}</span></p>
        </div>
      </div>

      {/* CONTENU : CARTE BANCAIRE */}
      {step === "carte" && (
        <div className="grid gap-4">
          <div className="bg-slate-50 border p-5 rounded-2xl grid gap-4">
            <div className="grid gap-1.5">
              <label className="text-sm font-medium text-slate-700">Numéro de carte</label>
              <div className="relative">
                <CreditCard className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" size={20} />
                <input type="text" placeholder="0000 0000 0000 0000" value={cardNumber} onChange={handleCardNumberChange} className="w-full pl-10 pr-4 py-3 rounded-xl border focus:outline-none focus:ring-2 focus:ring-indigo-600 font-mono text-lg" />
              </div>
            </div>
            <div className="grid grid-cols-2 gap-4">
              <div className="grid gap-1.5">
                <label className="text-sm font-medium text-slate-700">Expiration</label>
                <input type="text" placeholder="MM/YY" value={expiry} onChange={handleExpiryChange} className="w-full px-4 py-3 rounded-xl border focus:outline-none focus:ring-2 focus:ring-indigo-600 font-mono text-lg" />
              </div>
              <div className="grid gap-1.5">
                <label className="text-sm font-medium text-slate-700">CVC</label>
                <input type="text" placeholder="123" maxLength={3} value={cvc} onChange={(e) => setCvc(e.target.value.replace(/\D/g, ""))} className="w-full px-4 py-3 rounded-xl border focus:outline-none focus:ring-2 focus:ring-indigo-600 font-mono text-lg" />
              </div>
            </div>
          </div>
          <div className="flex items-center gap-2 text-xs text-green-700 bg-green-50 p-3 rounded-xl border border-green-200">
            <Lock size={16}/> Paiement chiffré et 100% sécurisé.
          </div>
          {error && <p className="text-sm text-red-600 bg-red-50 p-3 rounded-lg">{error}</p>}
          <Button onClick={() => payer("CarteBancaire")} disabled={busy || cardNumber.length < 19 || expiry.length < 5 || cvc.length < 3} size="lg" className="w-full h-14 text-lg rounded-xl mt-2">
            {busy ? <Loader2 className="animate-spin mr-2" size={20}/> : `Payer ${totalFormate}`}
          </Button>
        </div>
      )}

      {/* CONTENU : PORTEFEUILLE MOBILE */}
      {step === "mobile" && (
        <div className="grid gap-4">
           <div className="bg-slate-50 border p-8 rounded-2xl text-center">
             <div className="bg-indigo-100 w-16 h-16 rounded-full flex items-center justify-center mx-auto mb-4">
                <Smartphone size={32} className="text-indigo-600" />
             </div>
             <p className="font-bold text-slate-900 text-lg mb-1">Paiement mobile</p>
             <p className="text-sm text-slate-500">Vous recevrez une demande de paiement sur votre téléphone.</p>
           </div>
           {error && <p className="text-sm text-red-600 bg-red-50 p-3 rounded-lg">{error}</p>}
           <Button onClick={() => payer("PortefeuilleMobile")} disabled={busy} size="lg" className="w-full h-14 text-lg rounded-xl mt-2">
             {busy ? <Loader2 className="animate-spin mr-2" size={20}/> : `Confirmer le paiement`}
           </Button>
        </div>
      )}

      {/* CONTENU : POINT DE VENTE (FLEXBOX POUR COLLER LE BOUTON EN BAS) */}
      {step === "point-de-vente" && (
        <div className="flex flex-col h-[400px]"> {/* Hauteur fixe pour maîtriser le scroll */}
          
          {/* Liste des points de vente */}
          <div className="flex-1 min-h-0 overflow-hidden">
            <PointVenteSelector 
              selectedId={pointId} 
              onSelect={(id) => setPointId(id)} 
            />
          </div>

          {/* Footer fixe : Alerte + Bouton */}
          <div className="shrink-0 pt-4 border-t mt-2 bg-white">
            <div className="bg-amber-50 text-amber-800 text-xs p-3 rounded-xl border border-amber-200 flex items-start gap-2 mb-3">
              <span className="text-lg leading-none">⏳</span>
              <p>Votre réservation est valable <strong>48h</strong>. Passé ce délai, les billets seront remis en vente.</p>
            </div>
            
            {error && <p className="text-sm text-red-600 bg-red-50 p-2 rounded-lg mb-2">{error}</p>}

            <Button 
              onClick={() => payer("PointDeVente")} 
              disabled={busy || pointId === null} 
              size="lg"
              className="w-full h-14 text-lg rounded-xl shadow-lg shadow-indigo-500/20 bg-indigo-600 hover:bg-indigo-700"
            >
              {busy ? <Loader2 className="animate-spin mr-2" size={20}/> : "Confirmer la réservation"}
            </Button>
          </div>
        </div>
      )}
    </div>
  )
}