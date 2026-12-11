"use client"

import { useEffect, useState } from "react"
import { 
  MapPin, Navigation, Loader2, CheckCircle2, 
  Clock, Search, Map as MapIcon, ExternalLink 
} from "lucide-react"
import { ApiError, enregistrerDomicile, pointsVenteProches, type PointVenteProche } from "@/lib/billetterie-client"
import { Button } from "@/components/ui/button"
import { Input } from "@/components/ui/input"

export function PointVenteSelector({ 
  selectedId, 
  onSelect 
}: { 
  selectedId: number | null; 
  onSelect: (id: number) => void 
}) {
  const [points, setPoints] = useState<PointVenteProche[]>([])
  const [loading, setLoading] = useState(true)
  const [needsPosition, setNeedsPosition] = useState(false)
  const [saveHome, setSaveHome] = useState(true)
  const [error, setError] = useState<string | null>(null)
  const [searchQuery, setSearchQuery] = useState("")

  // Chargement initial (via domicile enregistré)
  useEffect(() => {
    loadDefaultPoints()
  }, [])

    async function loadDefaultPoints() {
    setLoading(true); setError(null)
    try {
      const p = await pointsVenteProches({ limite: 10 })
      setPoints(p); setNeedsPosition(false)
      if (p.length > 0 && !selectedId) onSelect(p[0].id)
    } catch (e: any) {
      // C'EST ICI QU'ON GÈRE L'ERREUR 400
      if (e.status === 400) {
        // L'API dit "Je ne connais pas ta position"
        setNeedsPosition(true)
        setError(null) // On efface l'erreur pour afficher l'écran "Me localiser"
      } else {
        // Une autre erreur (ex: 500)
        setError(e.message)
      }
    } finally {
      setLoading(false)
    }
  }
  function useMyPosition() {
    setError(null)
    if (!navigator.geolocation) return setError("La géolocalisation n'est pas disponible.")
    setLoading(true)
    
    navigator.geolocation.getCurrentPosition(
      async ({ coords }) => {
        try {
          if (saveHome) await enregistrerDomicile({ latitude: coords.latitude, longitude: coords.longitude })
          const p = await pointsVenteProches({ latitude: coords.latitude, longitude: coords.longitude, limite: 10 })
          setPoints(p); setNeedsPosition(false)
          if (p.length > 0) onSelect(p[0].id)
        } catch (e) { 
          setError((e as Error).message) 
        } finally {
          setLoading(false)
        }
      },
      () => {
        setError("Position refusée. Veuillez autoriser la localisation dans votre navigateur.")
        setLoading(false)
        setNeedsPosition(true)
      }
    )
  }

  // Filtrage local par nom ou ville
  const filteredPoints = points.filter(p => 
    p.nom.toLowerCase().includes(searchQuery.toLowerCase()) || 
    p.ville.toLowerCase().includes(searchQuery.toLowerCase())
  )

  // --- ÉTAT 1 : CHARGEMENT ---
  if (loading) {
    return (
      <div className="grid gap-3 py-4">
        <div className="h-12 bg-slate-100 animate-pulse rounded-xl w-full" />
        <div className="h-24 bg-slate-100 animate-pulse rounded-2xl w-full" />
        <div className="h-24 bg-slate-100 animate-pulse rounded-2xl w-full" />
        <div className="h-24 bg-slate-100 animate-pulse rounded-2xl w-full" />
      </div>
    )
  }

  // --- ÉTAT 2 : BESOIN DE POSITION (Domicile non enregistré) ---
  if (needsPosition) {
    return (
      <div className="text-center p-8 border-2 border-dashed rounded-2xl bg-slate-50 my-4">
        <div className="bg-indigo-100 w-16 h-16 rounded-full flex items-center justify-center mx-auto mb-4">
          <MapPin className="text-indigo-600" size={28} />
        </div>
        <h3 className="font-bold text-slate-900 text-lg mb-2">Où êtes-vous ?</h3>
        <p className="text-sm text-slate-500 mb-6 max-w-xs mx-auto">
          Autorisez la géolocalisation pour trouver le point de vente le plus proche de vous.
        </p>
        
        <label className="flex items-center justify-center gap-2 mb-4 text-sm font-medium text-slate-700 cursor-pointer">
          <input type="checkbox" checked={saveHome} onChange={(e) => setSaveHome(e.target.checked)} className="rounded text-indigo-600 focus:ring-indigo-600 w-4 h-4" />
          Enregistrer cette position comme domicile
        </label>
        
        <Button type="button" onClick={useMyPosition} size="lg" className="w-full h-12 rounded-xl shadow-lg shadow-indigo-500/20">
          <Navigation size={18} className="mr-2" /> Utiliser ma position GPS
        </Button>

        {error && <p className="text-sm text-red-600 mt-4">{error}</p>}
      </div>
    )
  }

  // --- ÉTAT 3 : LISTE DES POINTS DE VENTE ---
  return (
    <div className="grid gap-4">
      
      {/* Barre de recherche et bouton GPS */}
      <div className="flex gap-2">
        <div className="relative flex-1">
          <Search className="absolute left-3 top-1/2 -translate-y-1/2 text-slate-400" size={18} />
          <Input 
            placeholder="Rechercher un point de vente..." 
            value={searchQuery}
            onChange={(e) => setSearchQuery(e.target.value)}
            className="pl-10 h-12 rounded-xl bg-slate-50 border-slate-200 focus:bg-white transition-colors"
          />
        </div>
        <Button 
          variant="outline" 
          onClick={useMyPosition}
          className="h-12 w-12 rounded-xl shrink-0 border-slate-200 hover:bg-indigo-50 hover:text-indigo-600"
          title="Actualiser ma position GPS"
        >
          <Navigation size={20} />
        </Button>
      </div>

      {error && <p className="text-sm text-red-600 bg-red-50 p-3 rounded-lg">{error}</p>}

      {/* Liste des points de vente */}
      <div className="grid gap-3 max-h-[300px] overflow-y-auto pr-1 custom-scrollbar">
        {filteredPoints.length === 0 ? (
          <p className="text-center text-sm text-slate-500 py-6">Aucun point de vente trouvé.</p>
        ) : (
          filteredPoints.map((p) => {
            const isSelected = selectedId === p.id;
            return (
              <div 
                key={p.id} 
                onClick={() => onSelect(p.id)}
                className={`relative flex cursor-pointer items-start gap-4 rounded-2xl border p-4 transition-all duration-200 ${isSelected ? 'border-indigo-600 bg-indigo-50/40 shadow-sm ring-1 ring-indigo-600' : 'border-slate-200 hover:border-slate-300 hover:bg-slate-50'}`}
              >
                {/* Indicateur de sélection */}
                <div className="mt-1 shrink-0">
                  <div className={`w-5 h-5 rounded-full border flex items-center justify-center transition-colors ${isSelected ? 'border-indigo-600 bg-indigo-600' : 'border-slate-300'}`}>
                    {isSelected && <CheckCircle2 size={14} className="text-white" />}
                  </div>
                </div>

                {/* Infos */}
                <div className="flex-1 min-w-0">
                  <div className="flex justify-between items-start mb-1">
                    <h4 className="font-bold text-slate-900 truncate pr-2">{p.nom}</h4>
                    <span className={`text-xs font-bold px-2 py-1 rounded-lg shrink-0 ${isSelected ? 'bg-indigo-100 text-indigo-700' : 'bg-slate-100 text-slate-600'}`}>
                      {p.distanceKm.toFixed(1)} km
                    </span>
                  </div>
                  
                  <p className="text-sm text-slate-500 line-clamp-1 mb-2">{p.adresse}, {p.ville}</p>
                  
                  <div className="flex flex-wrap items-center gap-3 text-xs">
                    {p.horaires && (
                      <span className="flex items-center gap-1 font-medium text-emerald-600 bg-emerald-50 px-2 py-1 rounded-md">
                        <Clock size={12} /> {p.horaires}
                      </span>
                    )}
                    <a 
                      href={`https://www.google.com/maps/search/?api=1&query=${p.latitude},${p.longitude}`}
                      target="_blank"
                      rel="noopener noreferrer"
                      onClick={(e) => e.stopPropagation()} // Empêche de sélectionner le point en cliquant sur le lien
                      className="flex items-center gap-1 font-medium text-slate-500 hover:text-indigo-600 transition-colors"
                    >
                      <MapIcon size={12} /> Itinéraire <ExternalLink size={10} />
                    </a>
                  </div>
                </div>
              </div>
            )
          })
        )}
      </div>
    </div>
  )
}