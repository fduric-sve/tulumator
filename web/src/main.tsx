import { Component, type ReactNode } from 'react'
import { createRoot } from 'react-dom/client'
import Host from './Host'
import { SensorPage } from './mini'
import Play from './Play'
// Only the Latin subsets (latin-ext carries č, ć, š, ž and đ); the packages also hold Cyrillic, Hebrew, Arabic and Korean.
import '@fontsource/rubik/latin-500.css'
import '@fontsource/rubik/latin-ext-500.css'
import '@fontsource/rubik/latin-700.css'
import '@fontsource/rubik/latin-ext-700.css'
import '@fontsource/rubik/latin-900.css'
import '@fontsource/rubik/latin-ext-900.css'
import '@fontsource/bagel-fat-one/latin-400.css'
import '@fontsource/bagel-fat-one/latin-ext-400.css'
import './styles.css'
import { startI18n } from './i18n'

startI18n()

/** A screen that broke while drawing itself says so and offers a reload, instead of going blank. The server has the game. */
class Boundary extends Component<{ children: ReactNode }, { failed: boolean }> {
  state = { failed: false }
  static getDerivedStateFromError() {
    return { failed: true }
  }
  componentDidCatch(error: unknown) {
    console.error(error)
  }
  render() {
    if (!this.state.failed) return this.props.children
    return (
      <div className="splash">
        Nešto je pošlo po zlu.
        <button className="big" onClick={() => location.reload()}>
          Osvježi
        </button>
      </div>
    )
  }
}

// Two screens, one app: /host is the TV, everything else is the phone controller. (/senzori shows what a phone's sensors give.)
const path = location.pathname
createRoot(document.getElementById('root')!).render(<Boundary>{path.startsWith('/host') ? <Host /> : path.startsWith('/senzori') ? <SensorPage /> : <Play />}</Boundary>)
