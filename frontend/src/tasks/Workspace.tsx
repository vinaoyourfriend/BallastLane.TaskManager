import { useState } from 'react'
import type { ApiClient, TaskItem, TaskStatus, TaskWrite, User } from '../api/types'
import { Brand } from '../components/Brand'
import { Icon } from '../components/Icon'
import { submissionError } from '../forms'
import { DeleteConfirmation } from './DeleteConfirmation'
import { TaskForm } from './TaskForm'
import { TaskList } from './TaskList'
import { TaskToolbar } from './TaskToolbar'
import { useTasks } from './useTasks'

type ActiveDialog = { kind: 'create' } | { kind: 'edit' | 'delete'; task: TaskItem } | null

export function Workspace({
  api,
  user,
  onSignedOut,
}: {
  api: ApiClient
  user: User
  onSignedOut: () => void
}) {
  const { tasks, phase, loadError, reload, create, update, remove: removeTask } = useTasks(api)
  const [actionError, setActionError] = useState('')
  const [notice, setNotice] = useState('')
  const [filter, setFilter] = useState<TaskStatus | 'All'>('All')
  const [search, setSearch] = useState('')
  const [dialog, setDialog] = useState<ActiveDialog>(null)
  const [signingOut, setSigningOut] = useState(false)

  async function logout() {
    setSigningOut(true)
    setActionError('')
    try {
      await api.logout()
      onSignedOut()
    } catch (error) {
      setActionError(submissionError(error, []).message)
    } finally {
      setSigningOut(false)
    }
  }
  async function save(input: TaskWrite) {
    if (dialog?.kind === 'edit') {
      const id = dialog.task.id
      await update(id, input)
      setNotice('Task updated.')
    } else {
      await create(input)
      setFilter('All')
      setSearch('')
      setNotice('Task created.')
    }
    setDialog(null)
  }
  async function remove(task: TaskItem) {
    await removeTask(task.id)
    setDialog(null)
    setNotice('Task deleted.')
  }

  const counts = {
    All: tasks.length,
    ToDo: tasks.filter((task) => task.status === 'ToDo').length,
    InProgress: tasks.filter((task) => task.status === 'InProgress').length,
    Done: tasks.filter((task) => task.status === 'Done').length,
  }
  const query = search.trim().toLocaleLowerCase('en')
  const visible = tasks.filter(
    (task) =>
      (filter === 'All' || task.status === filter) &&
      (task.title + ' ' + task.description).toLocaleLowerCase('en').includes(query),
  )

  return (
    <div className="workspace">
      <header className="app-header">
        <div className="header-inner">
          <Brand />
          <div className="account-menu">
            <span className="avatar" aria-hidden="true">
              {user.email[0].toUpperCase()}
            </span>
            <span className="account-email" title={user.email}>
              {user.email}
            </span>
            <button className="button quiet signout" disabled={signingOut} onClick={logout}>
              <Icon name="logout" size={17} />
              <span>{signingOut ? 'Signing out...' : 'Sign out'}</span>
            </button>
          </div>
        </div>
      </header>
      <main className="workspace-main">
        <section className="workspace-intro">
          <div>
            <p className="eyebrow">YOUR WORKSPACE</p>
            <h1>
              Your tasks<span className="accent">.</span>
            </h1>
            <p className="intro-description">A clear view of what is next. One step at a time.</p>
          </div>
          <button
            className="button primary add-task"
            disabled={phase !== 'ready'}
            onClick={() => setDialog({ kind: 'create' })}
          >
            <Icon name="plus" size={19} />
            New task
          </button>
        </section>
        <section className="stats-grid" aria-label="Task overview">
          <div className="stat-card">
            <span className="stat-label">ALL TASKS</span>
            <strong>{phase === 'ready' ? counts.All : '--'}</strong>
            <span className="stat-note">A little structure for your day</span>
          </div>
          <div className="stat-card">
            <span className="stat-label">
              <i className="status-dot progress" />
              IN PROGRESS
            </span>
            <strong>{phase === 'ready' ? counts.InProgress : '--'}</strong>
            <span className="stat-note">Small steps, moving forward</span>
          </div>
          <div className="stat-card done-stat">
            <span className="stat-label">
              <i className="status-dot done" />
              COMPLETED
            </span>
            <strong>{phase === 'ready' ? counts.Done : '--'}</strong>
            <span className="stat-note">Make room for the next thing</span>
          </div>
        </section>
        {notice && (
          <p className="notice workspace-notice" role="status">
            <Icon name="check" size={17} />
            {notice}
          </p>
        )}
        {actionError && (
          <div className="error-banner" role="alert">
            {actionError}
          </div>
        )}
        <section className="task-panel" aria-label="Task workspace">
          <TaskToolbar
            filter={filter}
            onFilterChange={setFilter}
            search={search}
            onSearchChange={setSearch}
            counts={counts}
            loading={phase === 'loading'}
            onRefresh={reload}
          />
          {phase === 'loading' && (
            <div className="panel-state" role="status">
              <span className="spinner" />
              Loading your tasks...
            </div>
          )}
          {phase === 'error' && (
            <div className="panel-state">
              <div className="error-banner" role="alert">
                {loadError}
              </div>
              <button className="button secondary" onClick={reload}>
                Try again
              </button>
            </div>
          )}
          {phase === 'ready' && visible.length > 0 && (
            <TaskList
              tasks={visible}
              onEdit={(task) => setDialog({ kind: 'edit', task })}
              onDelete={(task) => setDialog({ kind: 'delete', task })}
            />
          )}
          {phase === 'ready' && visible.length === 0 && (
            <div className="panel-state empty-state">
              <span className="empty-icon">
                <Icon name="check" size={30} />
              </span>
              <h2>{tasks.length ? 'Nothing in this view.' : 'A little space to get started.'}</h2>
              <p>
                {tasks.length
                  ? 'Try another status or a different search.'
                  : 'Add your first task and give your next step a little direction.'}
              </p>
              {tasks.length ? (
                <button
                  className="button secondary"
                  onClick={() => {
                    setFilter('All')
                    setSearch('')
                  }}
                >
                  Clear filters
                </button>
              ) : (
                <button className="button primary" onClick={() => setDialog({ kind: 'create' })}>
                  <Icon name="plus" size={17} />
                  Create your first task
                </button>
              )}
            </div>
          )}
          <div className="panel-footer">
            <span>
              {phase === 'ready'
                ? visible.length + ' of ' + tasks.length + ' tasks'
                : 'Your task workspace'}
            </span>
            <span className="footer-reminder">
              <span className="secure-dot" />A LITTLE PROGRESS COUNTS.
            </span>
          </div>
        </section>
        <footer className="workspace-footer">
          <span>Made for a clearer day.</span>
          <span>YOUR WORK. AT YOUR PACE.</span>
        </footer>
      </main>
      {dialog?.kind === 'create' && <TaskForm onSave={save} onClose={() => setDialog(null)} />}
      {dialog?.kind === 'edit' && (
        <TaskForm
          key={dialog.task.id}
          task={dialog.task}
          onSave={save}
          onClose={() => setDialog(null)}
        />
      )}
      {dialog?.kind === 'delete' && (
        <DeleteConfirmation
          task={dialog.task}
          onDelete={() => remove(dialog.task)}
          onClose={() => setDialog(null)}
        />
      )}
    </div>
  )
}
