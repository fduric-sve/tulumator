import { useMemo, useRef, type PointerEvent } from 'react'
import { feature } from 'topojson-client'
import type { GeometryCollection, Topology } from 'topojson-specification'
import world from 'world-atlas/countries-50m.json'

// The map is bundled (no tiles, no internet needed) and loaded lazily, only when a map round is played.

type Point = { lat: number; lng: number }
type Props = {
  /** west, south, east, north; the whole world when missing. */
  bounds?: number[] | null
  target?: Point | null
  pins?: (Point & { color: string; name?: string })[] | null
  /** The player's own tap (phone). */
  pick?: Point | null
  onPick?: (point: Point) => void
  /** How far the phone has zoomed in (1 = the whole frame). The view centres on the player's tap. */
  zoom?: number
}

const WORLD = [-170, -58, 180, 82]

/** Plain equirectangular projection, squeezed so shapes look right at the middle of the frame. */
function projection([west, south, east, north]: number[]) {
  const squeeze = Math.cos((((south + north) / 2) * Math.PI) / 180)
  return {
    width: (east - west) * squeeze,
    height: north - south,
    x: (lng: number) => (lng - west) * squeeze,
    y: (lat: number) => north - lat,
    lng: (x: number) => x / squeeze + west,
    lat: (y: number) => north - y,
  }
}

const topology = world as unknown as Topology
const countries = feature(topology, topology.objects.countries as GeometryCollection).features

function outlines(p: ReturnType<typeof projection>) {
  // A ring that crosses the 180th meridian jumps from one edge of the map to the other; carrying it on past the edge
  // keeps the shape whole instead of drawing a band across the whole map.
  const ring = (points: number[][]) => {
    let shift = 0
    let last: number | undefined
    return (
      'M' +
      points
        .map(([lng, lat]) => {
          if (last !== undefined && Math.abs(lng + shift - last) > 180) shift += lng + shift > last ? -360 : 360
          last = lng + shift
          return `${p.x(last).toFixed(2)},${p.y(lat).toFixed(2)}`
        })
        .join('L') +
      'Z'
    )
  }
  return countries
    .map(({ geometry }) =>
      geometry.type === 'Polygon' ? geometry.coordinates.map(ring).join('')
      : geometry.type === 'MultiPolygon' ? geometry.coordinates.map(polygon => polygon.map(ring).join('')).join('')
      : '',
    )
    .join('')
}

/** A dart stuck in the map at (x, y), tip down, with the thrower's name under it. */
function Dart({ x, y, size, color, name }: { x: number; y: number; size: number; color: string; name?: string }) {
  return (
    <g className="dart" transform={`translate(${x} ${y})`}>
      <g transform={`scale(${size})`}>
        <path d="M0 0L1.3-2" stroke="#241046" strokeWidth="0.35" strokeLinecap="round" />
        <path d="M1.3-2L3-4.6" stroke={color} strokeWidth="1.1" strokeLinecap="round" />
        <path d="M3-4.6l2.4-1.1-0.7 2.5zM3-4.6l-0.4-2.7 1.9 1.3z" fill={color} stroke="#241046" strokeWidth="0.2" strokeLinejoin="round" />
        <circle r="0.45" fill="#241046" />
      </g>
      {name && (
        <text y={size * 2} fontSize={size * 1.7} textAnchor="middle">
          {name}
        </text>
      )}
    </g>
  )
}

/** The right answer: a red pin with its tip on the spot. */
function Pin({ x, y, size }: { x: number; y: number; size: number }) {
  return (
    <g className="pin" transform={`translate(${x} ${y}) scale(${size})`}>
      <path d="M0 0C-2.4-3.2-3.4-4.8-3.4-6.6a3.4 3.4 0 0 1 6.8 0C3.4-4.8 2.4-3.2 0 0z" fill="#e5322d" stroke="#fff" strokeWidth="0.5" strokeLinejoin="round" />
      <circle cy="-6.6" r="1.3" fill="#fff" />
    </g>
  )
}

export default function WorldMap({ bounds, target, pins, pick, onPick, zoom = 1 }: Props) {
  const frame = bounds ?? WORLD
  const key = frame.join()
  const p = useMemo(() => projection(frame), [key])
  const land = useMemo(() => outlines(p), [p])
  const svg = useRef<SVGSVGElement>(null)
  const dot = p.height / 55 / zoom
  // Zoomed in, the view is a window of the frame around the player's tap (or the middle), kept inside the frame.
  const [w, h] = [p.width / zoom, p.height / zoom]
  const clamp = (value: number, most: number) => Math.min(Math.max(value, 0), most)
  const left = clamp((pick ? p.x(pick.lng) : p.width / 2) - w / 2, p.width - w)
  const top = clamp((pick ? p.y(pick.lat) : p.height / 2) - h / 2, p.height - h)

  const tap = (e: PointerEvent) => {
    if (!onPick || !svg.current) return
    const local = new DOMPoint(e.clientX, e.clientY).matrixTransform(svg.current.getScreenCTM()!.inverse())
    onPick({ lat: p.lat(local.y), lng: p.lng(local.x) })
  }

  return (
    <svg ref={svg} className="map" viewBox={`${left} ${top} ${w} ${h}`} onPointerDown={tap}>
      {/* The sea reaches far past the frame: on a phone the map area is taller than the frame, and that space shows more map. */}
      <rect className="sea" x={-p.width * 5} y={-p.height * 5} width={p.width * 11} height={p.height * 11} />
      <path className="land" d={land} />
      {target && pins?.map((pin, i) => <line key={i} className="miss" x1={p.x(pin.lng)} y1={p.y(pin.lat)} x2={p.x(target.lng)} y2={p.y(target.lat)} stroke={pin.color} />)}
      {pins?.map((pin, i) => <Dart key={i} x={p.x(pin.lng)} y={p.y(pin.lat)} size={dot * 1.7} color={pin.color} name={pin.name} />)}
      {target && <Pin x={p.x(target.lng)} y={p.y(target.lat)} size={dot * 0.9} />}
      {pick && <Dart x={p.x(pick.lng)} y={p.y(pick.lat)} size={dot * 1.4} color="var(--bg)" />}
    </svg>
  )
}
