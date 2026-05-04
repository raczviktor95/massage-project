import { Component, OnInit, inject } from '@angular/core';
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

@Component({
  selector: 'app-availability',
  standalone: true,
  imports: [NgFor, NgIf, DatePipe, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSnackBarModule],
  templateUrl: './availability.component.html',
  styleUrl: './availability.component.scss'
})
export class AvailabilityComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly availabilityService = inject(AvailabilityService);
  private readonly snackBar = inject(MatSnackBar);

  availabilities: Availability[] = [];
  editingAvailability: Availability | null = null;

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
        this.resetForm();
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

  private load(): void {
    this.availabilityService.listMine().subscribe((items) => this.availabilities = items);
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
