import { createRoot } from 'react-dom/client'
import Host from './Host'
import Play from './Play'
import '@fontsource/rubik/500.css'
import '@fontsource/rubik/700.css'
import '@fontsource/rubik/900.css'
import '@fontsource/bagel-fat-one/400.css'
import './styles.css'
import { startI18n } from './i18n'

startI18n()

// Two screens, one app: /host is the TV, everything else is the phone controller.
createRoot(document.getElementById('root')!).render(location.pathname.startsWith('/host') ? <Host /> : <Play />)
