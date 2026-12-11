// Ce fichier est recréé à chaque changement de page : il déclenche l'animation douce d'apparition.
export default function Template({ children }: { children: React.ReactNode }) {
  return <div className="animate-page">{children}</div>
}