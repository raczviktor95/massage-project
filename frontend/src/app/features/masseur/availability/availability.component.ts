import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe, NgFor, NgIf } from '@angular/common';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Observable } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Availability } from '../../../core/models/api.models';
import { AvailabilityService } from '../../../core/services/availability.service';

interface AvailabilityDay {
  dayKey: string;
  date: Date;
  label: string;
  shortLabel: string;
  items: Availability[];
}

@Component({
  selector: 'app-availability',
  standalone: true,
  imports: [NgFor, NgIf, DatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSnackBarModule],
  templateUrl: './availability.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './availability.component.scss'
})
export class AvailabilityComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly availabilityService = inject(AvailabilityService);
  private readonly snackBar = inject(MatSnackBar);

  availabilities: Availability[] = [];
  weekDays: AvailabilityDay[] = [];
  weekCursor = new Date();
  editingAvailability: Availability | null = null;
  isModalOpen = false;

  readonly form = this.fb.group({
    date: ['', Validators.required],
    start: ['', Validators.required],
    end: ['', Validators.required]
  });

  ngOnInit(): void {
    this.load();
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const { date, start, end } = this.form.getRawValue();
    const startTime = new Date(`${date}T${start}`).toISOString();
    const endTime = new Date(`${date}T${end}`).toISOString();
    const request: Observable<Availability | void> = this.editingAvailability?.id
      ? this.availabilityService.update(this.editingAvailability.id, startTime, endTime)
      : this.availabilityService.create(startTime, endTime);

    request.subscribe({
      next: () => {
        const message = this.editingAvailability ? 'Idősáv módosítva.' : 'Idősáv mentve.';
        this.closeModal();
        this.load();
        this.snackBar.open(message, 'OK', { duration: 2500 });
      },
      error: (error: HttpErrorResponse) => this.snackBar.open(error.error?.message || 'Nem sikerült menteni az idősávot.', 'OK', { duration: 4000 })
    });
  }

  edit(item: Availability): void {
    this.editingAvailability = item;
    const start = new Date(item.startTime);
    const end = new Date(item.endTime);

    this.form.setValue({
      date: this.dateInputValue(start),
      start: this.timeInputValue(start),
      end: this.timeInputValue(end)
    });
    this.isModalOpen = true;
  }

  openCreateForDay(day: AvailabilityDay): void {
    this.editingAvailability = null;
    this.form.setValue({
      date: this.dateInputValue(day.date),
      start: '09:00',
      end: '10:00'
    });
    this.isModalOpen = true;
  }

  delete(item: Availability): void {
    if (!item.id || !window.confirm('Biztosan törlöd ezt az idősávot?')) {
      return;
    }

    this.availabilityService.delete(item.id).subscribe({
      next: () => {
        if (this.editingAvailability?.id === item.id) {
          this.resetForm();
        }
        this.load();
        this.snackBar.open('Idősáv törölve.', 'OK', { duration: 2500 });
      },
      error: (error: HttpErrorResponse) => this.snackBar.open(error.error?.message || 'Nem sikerült törölni az idősávot.', 'OK', { duration: 4000 })
    });
  }

  resetForm(): void {
    this.editingAvailability = null;
    this.form.reset();
  }

  closeModal(): void {
    this.isModalOpen = false;
    this.resetForm();
  }

  previousWeek(): void {
    this.weekCursor = this.addDays(this.weekCursor, -7);
    this.weekDays = this.buildWeekDays(this.availabilities);
  }

  nextWeek(): void {
    this.weekCursor = this.addDays(this.weekCursor, 7);
    this.weekDays = this.buildWeekDays(this.availabilities);
  }

  currentWeek(): void {
    this.weekCursor = new Date();
    this.weekDays = this.buildWeekDays(this.availabilities);
  }

  weekTitle(): string {
    const days = this.buildWeekDays([]);
    const first = days[0]?.date;
    const last = days[days.length - 1]?.date;
    if (!first || !last) {
      return '';
    }

    const formatter = new Intl.DateTimeFormat('hu-HU', { month: 'short', day: 'numeric' });
    return `${formatter.format(first)} - ${formatter.format(last)}`;
  }

  private load(): void {
    this.availabilityService.listMine().subscribe((items) => {
      this.availabilities = [...items].sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());
      this.weekDays = this.buildWeekDays(this.availabilities);
    });
  }

  private buildWeekDays(availabilities: Availability[]): AvailabilityDay[] {
    const start = this.startOfWeek(this.weekCursor);
    const groups = new Map<string, AvailabilityDay>();

    Array.from({ length: 7 }, (_, index) => this.addDays(start, index)).forEach((date) => {
      const dayKey = this.dateInputValue(date);
      groups.set(dayKey, {
        dayKey,
        date,
        label: new Intl.DateTimeFormat('hu-HU', { weekday: 'long', month: 'long', day: 'numeric' }).format(date),
        shortLabel: new Intl.DateTimeFormat('hu-HU', { weekday: 'short' }).format(date),
        items: []
      });
    });

    availabilities.forEach((availability) => {
      const start = new Date(availability.startTime);
      const dayKey = this.dateInputValue(start);
      const existing = groups.get(dayKey);
      if (existing) {
        existing.items.push(availability);
      }
    });

    return [...groups.values()];
  }

  private startOfWeek(date: Date): Date {
    const result = new Date(date.getFullYear(), date.getMonth(), date.getDate());
    const day = result.getDay() || 7;
    result.setDate(result.getDate() - day + 1);
    return result;
  }

  private addDays(date: Date, days: number): Date {
    return new Date(date.getFullYear(), date.getMonth(), date.getDate() + days);
  }

  private dateInputValue(date: Date): string {
    const year = date.getFullYear();
    const month = `${date.getMonth() + 1}`.padStart(2, '0');
    const day = `${date.getDate()}`.padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private timeInputValue(date: Date): string {
    const hour = `${date.getHours()}`.padStart(2, '0');
    const minute = `${date.getMinutes()}`.padStart(2, '0');
    return `${hour}:${minute}`;
  }
}
