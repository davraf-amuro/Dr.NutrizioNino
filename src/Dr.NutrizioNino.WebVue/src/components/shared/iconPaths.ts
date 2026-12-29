/** Tracciati SVG disegnati su griglia 24x24, solo contorno. */
export const ICON_PATHS = {
  dashboard: 'M4 4h7v9H4zM13 4h7v5h-7zM13 11h7v9h-7zM4 15h7v5H4z',
  diary: 'M6 3h12a1 1 0 0 1 1 1v16a1 1 0 0 1-1 1H6zM6 3v18M10 8h5M10 12h5',
  analysis: 'M4 4v16h16M8 16v-4M12 16V8M16 16v-6',
  food: 'M12 8c-2-2-7-1.500-7 4 0 4 3 8 5 8 1 0 1-.5 2-.5s1 .5 2 .5c2 0 5-4 5-8 0-5.500-5-6-7-4zM12 8c0-2 1-4 3-5',
  recipe: 'M5 11h14v4a5 5 0 0 1-5 5h-4a5 5 0 0 1-5-5zM3 11h18M9 4v3M12 3v4M15 4v3',
  compare: 'M12 4v16M8 20h8M5 7h14M5 7l-3 6h6zM19 7l-3 6h6z',
  simulation: 'M4 7h9M17 7h3M4 17h3M11 17h9M15 5a2 2 0 1 1 0 4 2 2 0 0 1 0-4M9 15a2 2 0 1 1 0 4 2 2 0 0 1 0-4',
  settings: 'M12 9a3 3 0 1 1 0 6 3 3 0 0 1 0-6M12 3v3M12 18v3M3 12h3M18 12h3M5.600 5.600l2.100 2.100M16.300 16.300l2.100 2.100M5.600 18.400l2.100-2.100M16.300 7.700l2.100-2.100',
  issues: 'M12 4l9 16H3zM12 10v4M12 17v.01',
  users: 'M9 5a3 3 0 1 1 0 6 3 3 0 0 1 0-6M3 20c0-4 3-6 6-6s6 2 6 6M16 5.500a3 3 0 0 1 0 5M17 14c2.500.500 4 2.500 4 6',
  user: 'M12 4a4 4 0 1 1 0 8 4 4 0 0 1 0-8M4 21c0-4.500 4-7 8-7s8 2.500 8 7',
  menu: 'M4 6h16M4 12h16M4 18h16',
  collapse: 'M14 6l-6 6 6 6',
  expand: 'M10 6l6 6-6 6',
  star: 'M12 4l2.500 5.200 5.500.800-4 4 1 5.700-5-2.700-5 2.700 1-5.700-4-4 5.500-.800z',
  calendar: 'M4 6h16v14H4zM4 10h16M8 3v4M16 3v4',
  target: 'M12 3a9 9 0 1 1 0 18 9 9 0 0 1 0-18M12 8a4 4 0 1 1 0 8 4 4 0 0 1 0-8M12 12v.01',
  empty: 'M4 13l3-8h10l3 8v6H4zM4 13h5l1 2h4l1-2h5'
} as const

export type IconName = keyof typeof ICON_PATHS
