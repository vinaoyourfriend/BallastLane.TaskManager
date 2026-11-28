type HealthResponse = { status: string; service: string }

export async function getHealth(signal: AbortSignal): Promise<HealthResponse> {
  const response = await fetch('/api/health', { signal })
  if (!response.ok) throw new Error(`API returned ${response.status}`)
  const data: unknown = await response.json()
  if (typeof data !== 'object' || data === null ||
      !('status' in data) || data.status !== 'ok' ||
      !('service' in data) || typeof data.service !== 'string') {
    throw new Error('Unexpected health response')
  }
  return { status: data.status, service: data.service }
}
