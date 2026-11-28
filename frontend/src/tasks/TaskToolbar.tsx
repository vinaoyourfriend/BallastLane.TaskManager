import { statuses } from '../api/types'
import type { TaskStatus } from '../api/types'
import { Icon } from '../components/Icon'
import { statusLabels } from './status'

type TaskFilter = TaskStatus | 'All'
type TaskToolbarProps = {
  filter: TaskFilter
  onFilterChange: (filter: TaskFilter) => void
  search: string
  onSearchChange: (search: string) => void
  counts: Record<TaskFilter, number>
  loading: boolean
  onRefresh: () => void
}

export function TaskToolbar({
  filter,
  onFilterChange,
  search,
  onSearchChange,
  counts,
  loading,
  onRefresh,
}: TaskToolbarProps) {
  return (
    <div className="panel-toolbar">
      <div className="filter-tabs" aria-label="Filter tasks">
        {(['All', ...statuses] as const).map((status) => (
          <button
            key={status}
            aria-pressed={filter === status}
            className={filter === status ? 'active' : ''}
            onClick={() => onFilterChange(status)}
          >
            {status === 'All' ? 'All tasks' : statusLabels[status]}
            <span>{counts[status]}</span>
          </button>
        ))}
      </div>
      <div className="list-tools">
        <div className="search-box">
          <Icon name="search" size={17} />
          <label htmlFor="task-search" className="sr-only">
            Search tasks
          </label>
          <input
            id="task-search"
            type="search"
            placeholder="Search tasks..."
            value={search}
            onChange={(event) => onSearchChange(event.target.value)}
          />
        </div>
        <button
          className="icon-button"
          aria-label="Refresh tasks"
          onClick={onRefresh}
          disabled={loading}
        >
          <Icon name="refresh" size={18} />
        </button>
      </div>
    </div>
  )
}
