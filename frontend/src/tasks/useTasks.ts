import { useEffect, useState } from 'react'
import { ApiError } from '../api/client'
import type { ApiClient, TaskItem, TaskWrite } from '../api/types'
import { submissionError } from '../forms'

const sorted = (tasks: TaskItem[]) =>
  [...tasks].sort((a, b) => a.dueDate.localeCompare(b.dueDate) || a.id.localeCompare(b.id))

export function useTasks(api: ApiClient) {
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [phase, setPhase] = useState<'loading' | 'ready' | 'error'>('loading')
  const [loadError, setLoadError] = useState('')
  const [refresh, setRefresh] = useState(0)

  useEffect(() => {
    const controller = new AbortController()
    api
      .listTasks(controller.signal)
      .then((result) => {
        if (!controller.signal.aborted) {
          setTasks(result)
          setPhase('ready')
        }
      })
      .catch((error) => {
        if (!controller.signal.aborted) {
          setLoadError(submissionError(error, []).message)
          setPhase('error')
        }
      })
    return () => controller.abort()
  }, [api, refresh])

  function reload() {
    setPhase('loading')
    setLoadError('')
    setRefresh((value) => value + 1)
  }

  async function create(input: TaskWrite) {
    const task = await api.createTask(input)
    setTasks((previous) => sorted([...previous, task]))
  }

  async function update(id: string, input: TaskWrite) {
    await api.updateTask(id, input)
    setTasks((previous) =>
      sorted(previous.map((task) => (task.id === id ? { id, ...input } : task))),
    )
  }

  async function remove(id: string) {
    try {
      await api.deleteTask(id)
    } catch (error) {
      if (!(error instanceof ApiError) || error.status !== 404) throw error
    }
    setTasks((previous) => previous.filter((task) => task.id !== id))
  }

  return { tasks, phase, loadError, reload, create, update, remove }
}
