import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { NonNullableFormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { AuthService } from '../../../core/services/auth.service';
import { BookingDraftService } from '../../../core/services/booking-draft.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [ReactiveFormsModule, RouterLink, MatButtonModule, MatCardModule, MatFormFieldModule, MatInputModule],
  templateUrl: './login.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: '../auth.scss'
})
export class LoginComponent {
  private readonly fb = inject(NonNullableFormBuilder);
  private readonly auth = inject(AuthService);
  private readonly bookingDraft = inject(BookingDraftService);
  private readonly router = inject(Router);

  error = '';
  showPassword = false;

  readonly form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', Validators.required]
  });

  togglePasswordVisibility(): void {
    this.showPassword = !this.showPassword;
  }

  submit(): void {
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    this.auth.login(this.form.getRawValue()).subscribe({
      next: (session) => {
        const continueBooking = Boolean(this.bookingDraft.draft.massageTypeId && this.bookingDraft.draft.startTime);
        const target = session.role === 'admin'
          ? '/admin/settings'
          : continueBooking
            ? '/booking'
            : session.role === 'masseur'
              ? '/masseur/calendar'
              : '/booking';
        void this.router.navigateByUrl(target);
      },
      error: (error) => this.error = error.error?.message || 'Sikertelen belépés.'
    });
  }
}
