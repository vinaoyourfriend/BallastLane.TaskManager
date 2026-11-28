import { useEffect, useId, useRef } from 'react'
import type { ReactNode } from 'react'
import { Icon } from './Icon'

export function Modal({ title, subtitle, busy, onClose, children }: {
  title: string; subtitle?: string; busy: boolean; onClose: () => void; children: ReactNode
}) {
  const dialog = useRef<HTMLDialogElement>(null)
  const titleId = useId()
  useEffect(() => {
    const element = dialog.current
    const opener = document.activeElement
    if (!element?.open) element?.showModal()
    element?.querySelector<HTMLElement>('[data-initial-focus]')?.focus()
    return () => {
      element?.close()
      if (opener instanceof HTMLElement && opener.isConnected && !element?.contains(opener)) opener.focus()
    }
  }, [])
  return <dialog className="modal" ref={dialog} aria-labelledby={titleId}
    onCancel={event => { event.preventDefault(); if (!busy) onClose() }}
    onClick={event => { if (event.target === event.currentTarget && !busy) onClose() }}>
    <div className="modal-heading"><div><p className="eyebrow">YOUR WORKSPACE</p>
      <h2 id={titleId}>{title}</h2>{subtitle && <p className="muted">{subtitle}</p>}</div>
      <button className="icon-button" type="button" aria-label="Close dialog" disabled={busy} onClick={onClose}>
        <Icon name="close" /></button></div>
    {children}
  </dialog>
}
