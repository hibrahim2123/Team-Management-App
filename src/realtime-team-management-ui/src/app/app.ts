import { CommonModule } from '@angular/common';
import { HttpClient } from '@angular/common/http';
import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import {
  HubConnection,
  HubConnectionBuilder,
  HubConnectionState,
  LogLevel,
} from '@microsoft/signalr';

type TaskStatus = 'Backlog' | 'InProgress' | 'Review' | 'Done';

interface BoardTask {
  id: string;
  title: string;
  description: string;
  assignee: string;
  priority: string;
  status: TaskStatus;
  dueDate: string;
  updatedAt: string;
}

interface TaskBoardResponse {
  tasks: BoardTask[];
  lastUpdatedAt: string;
}

interface CreateTaskRequest {
  title: string;
  description: string;
  assignee: string;
  priority: string;
  status: TaskStatus;
  dueDate: string;
}

const apiBaseUrl = 'http://localhost:5286';
const statusMeta: Array<{ key: TaskStatus; label: string; tone: string }> = [
  { key: 'Backlog', label: 'Backlog', tone: 'sand' },
  { key: 'InProgress', label: 'In Progress', tone: 'ocean' },
  { key: 'Review', label: 'Review', tone: 'sun' },
  { key: 'Done', label: 'Done', tone: 'mint' },
];

@Component({
  selector: 'app-root',
  imports: [CommonModule, FormsModule],
  templateUrl: './app.html',
  styleUrl: './app.scss'
})
export class App implements OnInit, OnDestroy {
  private readonly http = inject(HttpClient);
  private hubConnection?: HubConnection;

  protected readonly title = 'Realtime Team Management';
  protected readonly statusMeta = statusMeta;
  protected readonly board = signal<TaskBoardResponse | null>(null);
  protected readonly isLoading = signal(true);
  protected readonly isSaving = signal(false);
  protected readonly isConnecting = signal(false);
  protected readonly errorMessage = signal('');
  protected readonly connectionState = signal('Offline');
  protected draftTask: CreateTaskRequest = this.createDefaultTask();
  protected readonly totalTasks = computed(() => this.board()?.tasks.length ?? 0);

  ngOnInit(): void {
    this.loadBoard();
    void this.connectToBoard();
  }

  ngOnDestroy(): void {
    if (this.hubConnection) {
      void this.hubConnection.stop();
    }
  }

  protected tasksFor(status: TaskStatus): BoardTask[] {
    return this.board()?.tasks.filter((task) => task.status === status) ?? [];
  }

  protected createTask(): void {
    const task = {
      ...this.draftTask,
      title: this.draftTask.title.trim(),
      description: this.draftTask.description.trim(),
      assignee: this.draftTask.assignee.trim(),
      priority: this.draftTask.priority.trim(),
    };

    if (!task.title.trim() || !task.assignee.trim()) {
      this.errorMessage.set('Title and assignee are required.');
      return;
    }

    this.isSaving.set(true);
    this.errorMessage.set('');

    this.http.post<BoardTask>(`${apiBaseUrl}/api/tasks`, task).subscribe({
      next: () => {
        this.draftTask = this.createDefaultTask();
        this.isSaving.set(false);
        this.loadBoard();
      },
      error: () => {
        this.errorMessage.set('Task could not be created. Check whether the API is running.');
        this.isSaving.set(false);
      },
    });
  }

  protected moveTask(task: BoardTask, status: TaskStatus): void {
    if (task.status === status) {
      return;
    }

    this.http.patch<BoardTask>(`${apiBaseUrl}/api/tasks/${task.id}/status`, { status }).subscribe({
      next: () => this.loadBoard(),
      error: () => this.errorMessage.set('Task status could not be updated.'),
    });
  }

  private loadBoard(): void {
    this.isLoading.set(true);

    this.http.get<TaskBoardResponse>(`${apiBaseUrl}/api/tasks`).subscribe({
      next: (board) => {
        this.board.set(board);
        this.isLoading.set(false);
      },
      error: () => {
        this.errorMessage.set('Board data could not be loaded. Start the API first.');
        this.isLoading.set(false);
      },
    });
  }

  private async connectToBoard(): Promise<void> {
    this.isConnecting.set(true);

    this.hubConnection = new HubConnectionBuilder()
      .withUrl(`${apiBaseUrl}/hubs/task-board`)
      .withAutomaticReconnect()
      .configureLogging(LogLevel.Warning)
      .build();

    this.hubConnection.on('BoardUpdated', (board: TaskBoardResponse) => {
      this.board.set(board);
      this.errorMessage.set('');
    });

    this.hubConnection.onreconnecting(() => {
      this.connectionState.set('Reconnecting');
    });

    this.hubConnection.onreconnected(() => {
      this.connectionState.set('Live');
    });

    this.hubConnection.onclose(() => {
      this.connectionState.set('Offline');
    });

    try {
      await this.hubConnection.start();
      this.connectionState.set(
        this.hubConnection.state === HubConnectionState.Connected ? 'Live' : 'Connecting'
      );
    } catch {
      this.connectionState.set('Offline');
      this.errorMessage.set('Realtime connection could not be established.');
    } finally {
      this.isConnecting.set(false);
    }
  }

  private createDefaultTask(): CreateTaskRequest {
    return {
      title: '',
      description: '',
      assignee: '',
      priority: 'Medium',
      status: 'Backlog',
      dueDate: new Date().toISOString().slice(0, 10),
    };
  }
}
