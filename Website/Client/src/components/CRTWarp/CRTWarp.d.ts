import type { CSSProperties } from 'react'

export interface CRTWarpProps {
  color?: string
  backgroundColor?: string
  lightMode?: boolean
  mask?: 'aperture' | 'shadow' | 'slot' | 'none'
  speed?: number
  variation?: number
  waveAmplitude?: number
  waveFrequency?: number
  levels?: number
  columns?: number
  persistence?: number
  curvature?: number
  corners?: number
  scanlineStrength?: number
  scanlineFrequency?: number
  maskStrength?: number
  bloom?: number
  bloomRadius?: number
  rgbShift?: number
  noise?: number
  flicker?: number
  interference?: number
  vignette?: number
  brightness?: number
  intro?: boolean
  mouseReact?: boolean
  mouseStrength?: number
  changeOnClick?: boolean
  dpr?: number
  fps?: number
  paused?: boolean
  className?: string
  style?: CSSProperties
}

export default function CRTWarp(props: CRTWarpProps): import('react').ReactElement
