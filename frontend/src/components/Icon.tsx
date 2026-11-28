type IconName =
  | 'check'
  | 'plus'
  | 'edit'
  | 'trash'
  | 'search'
  | 'close'
  | 'refresh'
  | 'logout'
  | 'arrow'
  | 'calendar'
const paths: Record<IconName, string> = {
  check: 'M5 12l4 4L19 6',
  plus: 'M12 5v14M5 12h14',
  edit: 'M16 4l4 4M4 20l5-1L21 7a2.8 2.8 0 0 0-4-4L5 15l-1 5',
  trash: 'M4 7h16M9 7V4h6v3M6 7l1 13h10l1-13M10 11v5M14 11v5',
  search: 'M21 21l-5-5M18 10a8 8 0 1 1-16 0 8 8 0 0 1 16 0',
  close: 'M6 6l12 12M6 18L18 6',
  refresh: 'M20 7v5h-5M4 17v-5h5M6 6a8 8 0 0 1 13 2M5 16a8 8 0 0 0 13 2',
  logout: 'M9 4H4v16h5M9 12h12M17 8l4 4-4 4',
  arrow: 'M4 12h16M15 7l5 5-5 5',
  calendar: 'M4 6h16v14H4V6M8 3v6M16 3v6M4 11h16',
}
export function Icon({ name, size = 20 }: { name: IconName; size?: number }) {
  return (
    <svg
      width={size}
      height={size}
      viewBox="0 0 24 24"
      fill="none"
      stroke="currentColor"
      strokeWidth="1.7"
      strokeLinecap="round"
      strokeLinejoin="round"
      aria-hidden="true"
      focusable="false"
    >
      <path d={paths[name]} />
    </svg>
  )
}
