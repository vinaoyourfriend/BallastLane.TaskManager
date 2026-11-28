import { useEffect, useState } from 'react'
import type { ApiClient, TaskItem, TaskStatus, TaskWrite, User } from '../api/types'
import { Brand } from '../components/Brand'
import { Icon } from '../components/Icon'
import { submissionError } from '../forms'
import { DeleteConfirmation } from './DeleteConfirmation'
import { TaskForm } from './TaskForm'
import { TaskList } from './TaskList'
import { statusLabels } from './status'

type ActiveDialog = { kind: 'create' } | { kind: 'edit' | 'delete'; task: TaskItem } | null
const sorted = (tasks: TaskItem[]) => [...tasks].sort((a, b) => a.dueDate.localeCompare(b.dueDate) || a.id.localeCompare(b.id))

export function Workspace({ api, user, onSignedOut }: { api: ApiClient; user: User; onSignedOut: () => void }) {
  const [tasks, setTasks] = useState<TaskItem[]>([])
  const [phase, setPhase] = useState<'loading' | 'ready' | 'error'>('loading')
  const [loadError, setLoadError] = useState('')
  const [actionError, setActionError] = useState('')
  const [notice, setNotice] = useState('')
  const [refresh, setRefresh] = useState(0)
  const [filter, setFilter] = useState<TaskStatus | 'All'>('All')
  const [search, setSearch] = useState('')
  const [dialog, setDialog] = useState<ActiveDialog>(null)
  const [signingOut, setSigningOut] = useState(false)

  useEffect(() => {
    const controller = new AbortController()
    api.listTasks(controller.signal).then(result => {
      if (!controller.signal.aborted) { setTasks(result); setPhase('ready') }
    }).catch(error => {
      if (!controller.signal.aborted) { setLoadError(submissionError(error, []).message); setPhase('error') }
    })
    return () => controller.abort()
  }, [api, refresh])

  function reload() { setPhase('loading'); setLoadError(''); setRefresh(value => value + 1) }

  async function logout() {
    setSigningOut(true); setActionError('')
    try { await api.logout(); onSignedOut() }
    catch (error) { setActionError(submissionError(error, []).message) }
    finally { setSigningOut(false) }
  }
  async function save(input: TaskWrite) {
    if (dialog?.kind === 'edit') {
      const id = dialog.task.id
      await api.updateTask(id, input)
      setTasks(previous => sorted(previous.map(task => task.id === id ? { id, ...input } : task)))
      setNotice('Task updated.')
    } else {
      const created = await api.createTask(input)
      setTasks(previous => sorted([...previous, created]))
      setFilter('All'); setSearch(''); setNotice('Task created.')
    }
    setDialog(null)
  }
  async function remove(task: TaskItem) {
    await api.deleteTask(task.id)
    setTasks(previous => previous.filter(item => item.id !== task.id))
    setDialog(null); setNotice('Task deleted.')
  }

  const counts = { All: tasks.length, ToDo: tasks.filter(task => task.status === 'ToDo').length,
    InProgress: tasks.filter(task => task.status === 'InProgress').length, Done: tasks.filter(task => task.status === 'Done').length }
  const query = search.trim().toLocaleLowerCase('en')
  const visible = tasks.filter(task => (filter === 'All' || task.status === filter)
    && (task.title + ' ' + task.description).toLocaleLowerCase('en').includes(query))

  return <div className="workspace">
    <header className="app-header"><div className="header-inner"><Brand /><div className="account-menu">
      <span className="avatar" aria-hidden="true">{user.email[0].toUpperCase()}</span>
      <span className="account-email" title={user.email}>{user.email}</span>
      <button className="button quiet signout" disabled={signingOut} onClick={logout}>
        <Icon name="logout" size={17} /><span>{signingOut ? 'Signing out...' : 'Sign out'}</span></button>
    </div></div></header>
    <main className="workspace-main">
      <section className="workspace-intro"><div><p className="eyebrow">YOUR WORKSPACE</p>
        <h1>Your tasks<span className="accent">.</span></h1>
        <p className="intro-description">A clear view of what is next. One step at a time.</p></div>
        <button className="button primary add-task" disabled={phase !== 'ready'} onClick={() => setDialog({ kind: 'create' })}>
          <Icon name="plus" size={19} />New task</button></section>
      <section className="stats-grid" aria-label="Task overview">
        <div className="stat-card"><span className="stat-label">ALL TASKS</span><strong>{phase === 'ready' ? counts.All : '--'}</strong>
          <span className="stat-note">A little structure for your day</span></div>
        <div className="stat-card"><span className="stat-label"><i className="status-dot progress" />IN PROGRESS</span>
          <strong>{phase === 'ready' ? counts.InProgress : '--'}</strong><span className="stat-note">Small steps, moving forward</span></div>
        <div className="stat-card done-stat"><span className="stat-label"><i className="status-dot done" />COMPLETED</span>
          <strong>{phase === 'ready' ? counts.Done : '--'}</strong><span className="stat-note">Make room for the next thing</span></div>
      </section>
      {notice && <p className="notice workspace-notice" role="status"><Icon name="check" size={17} />{notice}</p>}
      {actionError && <div className="error-banner" role="alert">{actionError}</div>}
      <section className="task-panel" aria-label="Task workspace">
        <div className="panel-toolbar"><div className="filter-tabs" aria-label="Filter tasks">
          {(['All', 'ToDo', 'InProgress', 'Done'] as const).map(status => <button key={status}
            aria-pressed={filter === status} className={filter === status ? 'active' : ''}
            onClick={() => setFilter(status)}>{status === 'All' ? 'All tasks' : statusLabels[status]}
            <span>{counts[status]}</span></button>)}</div>
          <div className="list-tools"><div className="search-box"><Icon name="search" size={17} />
            <label htmlFor="task-search" className="sr-only">Search tasks</label>
            <input id="task-search" type="search" placeholder="Search tasks..." value={search}
              onChange={event => setSearch(event.target.value)} /></div>
            <button className="icon-button" aria-label="Refresh tasks" onClick={reload}
              disabled={phase === 'loading'}><Icon name="refresh" size={18} /></button></div></div>
        {phase === 'loading' && <div className="panel-state" role="status"><span className="spinner" />Loading your tasks...</div>}
        {phase === 'error' && <div className="panel-state"><div className="error-banner" role="alert">{loadError}</div>
          <button className="button secondary" onClick={reload}>Try again</button></div>}
        {phase === 'ready' && visible.length > 0 && <TaskList tasks={visible}
          onEdit={task => setDialog({ kind: 'edit', task })} onDelete={task => setDialog({ kind: 'delete', task })} />}
        {phase === 'ready' && visible.length === 0 && <div className="panel-state empty-state">
          <span className="empty-icon"><Icon name="check" size={30} /></span>
          <h2>{tasks.length ? 'Nothing in this view.' : 'A little space to get started.'}</h2>
          <p>{tasks.length ? 'Try another status or a different search.' : 'Add your first task and give your next step a little direction.'}</p>
          {tasks.length ? <button className="button secondary" onClick={() => { setFilter('All'); setSearch('') }}>Clear filters</button>
            : <button className="button primary" onClick={() => setDialog({ kind: 'create' })}><Icon name="plus" size={17} />Create your first task</button>}
        </div>}
        <div className="panel-footer"><span>{phase === 'ready' ? visible.length + ' of ' + tasks.length + ' tasks' : 'Your task workspace'}</span>
          <span className="footer-reminder"><span className="secure-dot" />A LITTLE PROGRESS COUNTS.</span></div>
      </section>
      <footer className="workspace-footer"><span>Made for a clearer day.</span><span>YOUR WORK. AT YOUR PACE.</span></footer>
    </main>
    {dialog?.kind === 'create' && <TaskForm onSave={save} onClose={() => setDialog(null)} />}
    {dialog?.kind === 'edit' && <TaskForm key={dialog.task.id} task={dialog.task} onSave={save} onClose={() => setDialog(null)} />}
    {dialog?.kind === 'delete' && <DeleteConfirmation task={dialog.task} onDelete={() => remove(dialog.task)} onClose={() => setDialog(null)} />}
  </div>
}
