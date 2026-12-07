import { createRoot } from 'react-dom/client'
import Host from './Host'
import Play from './Play'
import '@fontsource/figtree/500.css'
import '@fontsource/figtree/700.css'
import '@fontsource/figtree/900.css'
import './styles.css'

// Two screens, one app: /host is the TV, everything else is the phone controller.
createRoot(document.getElementById('root')!).render(location.pathname.startsWith('/host') ? <Host /> : <Play />)
