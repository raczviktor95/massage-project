import { NgIf } from '@angular/common';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { ApplicationSettings } from '../../../core/models/api.models';
import { AdminService } from '../../../core/services/admin.service';

@Component({
  selector: 'app-admin-settings',
  standalone: true,
  imports: [NgIf, ReactiveFormsModule, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule, MatSnackBarModule],
  templateUrl: './admin-settings.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './admin-settings.component.scss'
})
export class AdminSettingsComponent implements OnInit {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly adminService = inject(AdminService);
  private readonly snackBar = inject(MatSnackBar);

  settingsId?: string;
  loading = false;

  readonly form = this.fb.group({
    availabilityMinAdvanceHours: [24, [Validators.required, Validators.min(0), Validators.max(720)]],
    availabilityMaxAdvanceDays: [90, [Validators.required, Validators.min(1), Validators.max(730)]],
    availabilityCancellationDeadlineHours: [24, [Validators.required, Validators.min(0), Validators.max(720)]]
  });

  ngOnInit(): void {
    this.adminService.getSettings().subscribe({
      next: (settings) => {
        this.settingsId = settings.id;
        this.form.setValue({
          availabilityMinAdvanceHours: settings.availabilityMinAdvanceHours,
          availabilityMaxAdvanceDays: settings.availabilityMaxAdvanceDays,
          availabilityCancellationDeadlineHours: settings.availabilityCancellationDeadlineHours
        });
      },
      error: (error) => this.snackBar.open(error.error?.message || 'Nem sikerült betölteni a beállításokat.', 'OK', { duration: 4000 })
    });
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.loading = true;
    const payload: ApplicationSettings = {
      id: this.settingsId,
      ...this.form.getRawValue()
    };

    this.adminService.updateSettings(payload).subscribe({
      next: (settings) => {
        this.loading = false;
        this.settingsId = settings.id;
        this.snackBar.open('Beállítások mentve.', 'OK', { duration: 2500 });
      },
      error: (error) => {
        this.loading = false;
        this.snackBar.open(error.error?.message || 'Nem sikerült menteni a beállításokat.', 'OK', { duration: 4000 });
      }
    });
  }
}
