import { Icon } from './Icon'

export function Brand() {
  return (
    <div className="brand">
      <span className="brand-mark">
        <Icon name="check" size={22} />
      </span>
      <span>
        Task<span className="brand-light">manager</span>
        <small>BY BALLAST LANE</small>
      </span>
    </div>
  )
}
