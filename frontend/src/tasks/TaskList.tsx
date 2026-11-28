import type { TaskItem } from '../api/types'
import { Icon } from '../components/Icon'
import { formatDueDate, isOverdue } from './dates'
import { statusLabels } from './status'

export function TaskList({
  tasks,
  onEdit,
  onDelete,
}: {
  tasks: TaskItem[]
  onEdit: (task: TaskItem) => void
  onDelete: (task: TaskItem) => void
}) {
  return (
    <div className="task-list-wrap">
      <div className="list-heading" aria-hidden="true">
        <span>TASK</span>
        <span>STATUS</span>
        <span>DUE DATE</span>
        <span />
      </div>
      <ul className="task-list" aria-label="Tasks">
        {tasks.map((task) => {
          const overdue = isOverdue(task)
          return (
            <li key={task.id}>
              <article
                className={'task-row' + (task.status === 'Done' ? ' completed' : '')}
                aria-label={task.title}
              >
                <div className="task-copy">
                  <span className={'task-indicator ' + task.status}>
                    {task.status === 'Done' && <Icon name="check" size={14} />}
                  </span>
                  <div>
                    <h3>{task.title}</h3>
                    {task.description && <p>{task.description}</p>}
                  </div>
                </div>
                <div>
                  <span className={'status-badge ' + task.status}>
                    <span />
                    {statusLabels[task.status]}
                  </span>
                </div>
                <div className={'task-date' + (overdue ? ' overdue' : '')}>
                  <span className="date-line">
                    <Icon name="calendar" size={15} />
                    <time dateTime={task.dueDate}>{formatDueDate(task.dueDate)}</time>
                  </span>
                  {overdue && <small>Overdue</small>}
                </div>
                <div className="task-actions">
                  <button
                    className="icon-button"
                    aria-label={'Edit task: ' + task.title}
                    onClick={() => onEdit(task)}
                  >
                    <Icon name="edit" size={18} />
                  </button>
                  <button
                    className="icon-button delete-action"
                    aria-label={'Delete task: ' + task.title}
                    onClick={() => onDelete(task)}
                  >
                    <Icon name="trash" size={18} />
                  </button>
                </div>
              </article>
            </li>
          )
        })}
      </ul>
    </div>
  )
}
