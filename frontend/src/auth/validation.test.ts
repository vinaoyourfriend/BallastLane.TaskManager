import { expect, it } from 'vitest'
import { validateCredentials } from './validation'

it('validates credentials without trimming the password or inventing new password rules', () => {
  expect(validateCredentials({ email: '', password: '' }, false)).toMatchObject({
    email: expect.any(Array),
    password: expect.any(Array),
  })
  expect(validateCredentials({ email: 'invalid', password: 'short' }, true)).toMatchObject({
    email: expect.any(Array),
    password: expect.any(Array),
  })
  expect(validateCredentials({ email: 'demo@example.test', password: 'short' }, false)).toEqual({})
  expect(
    validateCredentials({ email: 'demo@example.test', password: 'Password123!' }, true),
  ).toEqual({})
})
