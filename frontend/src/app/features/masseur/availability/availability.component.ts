import { Component, OnInit, inject } from '@angular/core';
import { DatePipe, NgFor, NgIf } from '@angular/common';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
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
    this.availabilityService
      .create(new Date(`${date}T${start}`).toISOString(), new Date(`${date}T${end}`).toISOString())
      .subscribe({
        next: () => {
          this.form.reset();
          this.load();
          this.snackBar.open('Idősáv mentve.', 'OK', { duration: 2500 });
        },
        error: (error) => this.snackBar.open(error.error?.message || 'Nem sikerült menteni az idősávot.', 'OK', { duration: 4000 })
      });
  }

  private load(): void {
    this.availabilityService.list().subscribe((items) => this.availabilities = items);
  }
}
