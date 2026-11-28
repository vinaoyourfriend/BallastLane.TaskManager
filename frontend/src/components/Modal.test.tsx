import { fireEvent, render, screen } from '@testing-library/react'
import { expect, it, vi } from 'vitest'
import { Modal } from './Modal'

it('closes on a backdrop click, not on padding inside the dialog', () => {
  const close = vi.fn()
  render(
    <Modal title="Task" onClose={close} busy={false}>
      <button>Continue</button>
    </Modal>,
  )
  const dialog = screen.getByRole('dialog')
  vi.spyOn(dialog, 'getBoundingClientRect').mockReturnValue(new DOMRect(100, 100, 400, 400))
  fireEvent.click(dialog, { clientX: 110, clientY: 110 })
  expect(close).not.toHaveBeenCalled()
  fireEvent.click(dialog, { clientX: 20, clientY: 20 })
  expect(close).toHaveBeenCalledOnce()
})
