"use client"

import { useState } from "react"
import { Button } from "@/components/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogHeader, DialogTitle } from "@/components/ui/dialog"
import type { Achat } from "@/lib/billetterie-client" 
import { PaiementBillet } from "./PaiementBillet"
import { QrBillet } from "./QrBillet"
import { CheckCircle2, Clock, MapPin, Calendar, Ticket } from "lucide-react"

export function AcheterDialog({
  typeBilletId, 
  quantite, 
  libelle, 
  total, 
  disabled, 
  label = "Acheter", 
  size, 
  onPurchased,
}: {
  typeBilletId: number
  quantite: number
  libelle: string
  total?: string
  disabled?: boolean
  label?: string
  size?: "default" | "sm" | "lg"
  onPurchased?: (achat: Achat) => void
}) {
  const [open, setOpen] = useState(false)
  const [achat, setAchat] = useState<Achat | null>(null)

  function handleOpenChange(value: boolean) {
    setOpen(value)
    if (!value) setTimeout(() => setAchat(null), 300)
  }

  return (
    <>
      <Button size={size} disabled={disabled} onClick={() => setOpen(true)}>
        {label}
      </Button>

      <Dialog open={open} onOpenChange={handleOpenChange}>
        <DialogContent className="max-h-[90vh] overflow-y-auto sm:max-w-md p-0 gap-0 overflow-hidden border-0 shadow-2xl">
          
          {/* Stepper (Barre d'étapes) */}
          <div className="bg-slate-50 border-b px-6 py-4 flex items-center justify-between text-sm">
            <div className="flex items-center gap-2 font-medium text-slate-900">
              <div className={`w-6 h-6 rounded-full flex items-center justify-center text-xs ${!achat ? 'bg-indigo-600 text-white' : 'bg-indigo-100 text-indigo-600'}`}>
                {achat ? <CheckCircle2 size={14} /> : "1"}
              </div>
              Paiement
            </div>
            <div className="h-px bg-slate-200 flex-1 mx-4" />
            <div className="flex items-center gap-2 font-medium text-slate-400">
              <div className={`w-6 h-6 rounded-full flex items-center justify-center text-xs ${achat ? 'bg-indigo-600 text-white' : 'bg-slate-200 text-slate-500'}`}>
                {achat ? <CheckCircle2 size={14} /> : "2"}
              </div>
              Billet
            </div>
          </div>

          <div className="p-6">
            {!achat ? (
              <>
                <DialogHeader className="mb-4 text-left">
                  <DialogTitle className="text-xl">Validation de la commande</DialogTitle>
                  <DialogDescription>
                    {quantite} × {libelle} {total ? `— ${total}` : ""}
                  </DialogDescription>
                </DialogHeader>
                <PaiementBillet
                  typeBilletId={typeBilletId}
                  quantite={quantite}
                  libelle={libelle}
                  totalFormate={total}
                  onSuccess={(a) => {
                    setAchat(a)
                    onPurchased?.(a)
                  }}
                />
              </>
            ) : (
              <>
                {/* ÉCRAN DE SUCCÈS : REÇU DE RÉSERVATION OU BILLET */}
                <DialogHeader className="mb-4 text-center">
                  <div className={`mx-auto w-12 h-12 rounded-full flex items-center justify-center mb-2 ${achat.statut === "Reserve" ? 'bg-amber-100 text-amber-600' : 'bg-green-100 text-green-600'}`}>
                    {achat.statut === "Reserve" ? <Clock size={24} /> : <CheckCircle2 size={24} />}
                  </div>
                  <DialogTitle className="text-xl">
                    {achat.statut === "Reserve" ? "Réservation confirmée" : "Paiement confirmé"}
                  </DialogTitle>
                  <DialogDescription>
                    {achat.statut === "Reserve"
                      ? "Votre place est bloquée. Présentez ce reçu pour la payer."
                      : "Votre billet est prêt. Présentez-le à l'entrée."}
                  </DialogDescription>
                </DialogHeader>
                
                {/* Le Billet / Reçu (Design Ticket) */}
                <div className={`rounded-2xl border overflow-hidden bg-white shadow-sm relative ${achat.statut === "Reserve" ? 'border-amber-200' : 'border-slate-200'}`}>
                  
                  {/* Bandeau couleur */}
                  <div className={`px-4 py-3 text-white flex justify-between items-center ${achat.statut === "Reserve" ? 'bg-amber-500' : 'bg-indigo-600'}`}>
                    <div className="flex items-center gap-2">
                      <Ticket size={18} />
                      <span className="font-bold text-sm tracking-wide">
                        {achat.statut === "Reserve" ? "REÇU DE RÉSERVATION" : "E-BILLET OFFICIEL"}
                      </span>
                    </div>
                    <span className="text-xs font-bold bg-white/20 px-2 py-1 rounded">
                      {achat.statut === "Reserve" ? "À PAYER" : "PAYÉ"}
                    </span>
                  </div>

                  {/* Infos */}
                  <div className="p-5 border-b border-dashed border-slate-200 relative">
                    {/* Encoches (décorations de ticket) */}
                    <div className="absolute -left-3 top-1/2 -translate-y-1/2 w-6 h-6 bg-slate-50 rounded-full border-r border-slate-200" />
                    <div className="absolute -right-3 top-1/2 -translate-y-1/2 w-6 h-6 bg-slate-50 rounded-full border-l border-slate-200" />
                    
                    <h3 className="font-bold text-lg text-slate-900 leading-tight mb-3">
                      {achat.evenementTitre}
                    </h3>
                    
                    {achat.statut === "Reserve" ? (
                      <div className="bg-amber-50 p-3 rounded-lg border border-amber-100">
                        <div className="flex items-center gap-2 text-amber-900 mb-1">
                          <MapPin size={16} />
                          <span className="font-bold text-sm">{achat.pointDeVenteNom}</span>
                        </div>
                        <p className="text-xs text-amber-700">{achat.pointDeVenteAdresse}</p>
                        
                        <div className="flex items-center gap-2 text-amber-900 mt-3">
                          <Calendar size={16} />
                          <span className="font-bold text-sm">À régler avant le :</span>
                        </div>
                        <p className="text-xs text-amber-700">
                          {achat.reservationExpireLe 
                            ? new Date(achat.reservationExpireLe).toLocaleString("fr-FR", { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' }) 
                            : "48 heures"}
                        </p>
                      </div>
                    ) : (
                      <div className="flex justify-between items-end bg-slate-50 p-3 rounded-lg">
                        <div>
                          <p className="text-xs text-slate-500 uppercase font-semibold mb-0.5">Type</p>
                          <p className="font-bold text-slate-900">{achat.typeBilletLibelle}</p>
                        </div>
                        <div className="text-right">
                          <p className="text-xs text-slate-500 uppercase font-semibold mb-0.5">Quantité</p>
                          <p className="font-bold text-slate-900">{achat.quantite} place(s)</p>
                        </div>
                      </div>
                    )}
                  </div>

                  {/* QR Code */}
                  <div className="p-1 flex flex-col items-center bg-slate-50">
                    <div className="bg-white p-3 rounded-xl shadow-sm border">
                      <QrBillet achat={achat} />
                    </div>
                    <p className="mt-3 font-mono text-xs text-slate-500 tracking-wider bg-slate-200 px-3 py-1 rounded-full">
                      {achat.codeBillet}
                    </p>
                  </div>
                </div>

                <Button 
                  variant={achat.statut === "Reserve" ? "outline" : "default"} 
                  className={`w-full mt-6 h-12 rounded-xl text-md font-bold ${achat.statut === "Reserve" ? 'border-amber-200 text-amber-700 hover:bg-amber-50' : ''}`}
                  onClick={() => handleOpenChange(false)}
                >
                  {achat.statut === "Reserve" ? "J'ai compris, je payerai sur place" : "Terminer"}
                </Button>
              </>
            )}
          </div>
        </DialogContent>
      </Dialog>
    </>
  )
}