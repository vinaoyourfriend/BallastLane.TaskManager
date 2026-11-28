import { describe, expect, it } from 'vitest'
import { validateCredentials, validateTask } from './validation'

const valid = {
  title: 'Review API',
  description: '',
  status: 'ToDo' as const,
  dueDate: '2026-12-15',
}

describe('task form validation', () => {
  it('requires a nonblank title and a real non-default due date', () => {
    expect(validateTask({ ...valid, title: '  ', dueDate: '' })).toMatchObject({
      title: expect.any(Array),
      dueDate: expect.any(Array),
    })
    for (const dueDate of ['0000-01-01', '0001-01-01', '2026-02-30', '2026-12-15T12:00:00Z']) {
      expect(validateTask({ ...valid, dueDate })).toHaveProperty('dueDate')
    }
  })
  it('checks trimmed length limits and allows overdue dates', () => {
    expect(
      validateTask({ ...valid, title: 'x'.repeat(201), description: 'x'.repeat(2001) }),
    ).toMatchObject({ title: expect.any(Array), description: expect.any(Array) })
    expect(validateTask({ ...valid, title: '  Demo  ', dueDate: '2020-01-01' })).toEqual({})
  })
  it('validates credentials without trimming the password or inventing new password rules', () => {
    expect(validateCredentials({ email: '', password: '' }, false)).toMatchObject({
      email: expect.any(Array),
      password: expect.any(Array),
    })
    expect(validateCredentials({ email: 'invalid', password: 'short' }, true)).toMatchObject({
      email: expect.any(Array),
      password: expect.any(Array),
    })
    expect(validateCredentials({ email: 'demo@example.test', password: 'short' }, false)).toEqual(
      {},
    )
    expect(
      validateCredentials({ email: 'demo@example.test', password: 'Password123!' }, true),
    ).toEqual({})
  })
})
