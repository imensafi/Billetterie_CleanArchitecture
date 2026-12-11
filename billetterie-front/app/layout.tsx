import type { Metadata, Viewport } from 'next'
import { Navbar } from '@/components/navbar'
import { Providers } from '@/components/providers'
import './globals.css'

export const metadata: Metadata = {
  title: 'Billetterie – Réservez vos billets',
  description: "Application de billetterie : consultez les événements et achetez vos billets en ligne.",
  generator: 'v0.app',
}

export const viewport: Viewport = {
  themeColor: '#5b3fd6',
  width: 'device-width',
  initialScale: 1,
}

export default function RootLayout({
  children,
}: Readonly<{
  children: React.ReactNode
}>) {
  return (
    <html lang="fr">
      <body className="flex min-h-screen flex-col font-sans antialiased">
        <Providers>
          <Navbar />
          <main className="mx-auto w-full max-w-6xl flex-1 px-4 pt-24 pb-10">{children}</main>
          <footer className="border-t bg-card/60">
            <div className="mx-auto flex max-w-6xl flex-col items-center justify-between gap-1 px-4 py-4 text-xs text-muted-foreground sm:flex-row">
              <p>© {new Date().getFullYear()} Billetterie – Projet d&apos;examen .NET</p>
              <p>API ASP.NET Core · Next.js</p>
            </div>
          </footer>
        </Providers>
      </body>
    </html>
  )
}