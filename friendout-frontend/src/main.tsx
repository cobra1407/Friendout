import { StrictMode } from 'react'
import { createRoot } from 'react-dom/client'
import './index.css'
import App from './App.tsx'
import { applySeasonFavicon } from '@/lib/seasonLogo'

// Done here and not in index.html: the CSP (nginx.conf) forbids inline scripts.
applySeasonFavicon()

createRoot(document.getElementById('root')!).render(
    <StrictMode>
        <App />
    </StrictMode>,
)
