# Front : paiement, point de vente le plus proche, QR code

1. Copie `billetterie-client.ts` dans `lib/` (il remplace l'ancien : mêmes fonctions + modes de paiement, points de vente, QR code, contrôle).
2. Copie les composants dans `components/` (ex. `components/achats/`) :
   - `PaiementBillet.tsx` : choix du mode de paiement et du point de vente le plus proche (position GPS ou domicile enregistré) ; appelle `acheter(...)`.
   - `QrBillet.tsx` : affiche le QR code d'un achat (à mettre dans « Mes billets » et après l'achat).
   - `ControleBillets.tsx` : page admin pour encaisser une réservation ou valider l'entrée.
3. Utilisation :
   ```tsx
   <PaiementBillet typeBilletId={tier.id} quantite={qte} onSuccess={(achat) => setAchat(achat)} />
   {achat && <QrBillet achat={achat} />}
   ```
4. `.env.local` : `NEXT_PUBLIC_API_URL=http://localhost:5194`
5. Les alias `@/lib/...` supposent la config Next.js par défaut ; adapte les imports sinon.
