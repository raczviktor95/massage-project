import { Component, OnDestroy, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { NavigationEnd, Router, RouterLink, RouterOutlet } from '@angular/router';
import { AsyncPipe, NgIf } from '@angular/common';
import { MatToolbarModule } from '@angular/material/toolbar';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { Subscription, filter, interval } from 'rxjs';
import { AppointmentService } from './core/services/appointment.service';
import { AuthService } from './core/services/auth.service';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [RouterOutlet, RouterLink, AsyncPipe, NgIf, MatToolbarModule, MatButtonModule, MatIconModule],
  templateUrl: './app.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './app.component.scss'
})
export class AppComponent {
  private readonly router = inject(Router);
  private readonly appointments = inject(AppointmentService);
  readonly auth = inject(AuthService);
  pendingApprovals = 0;

  private readonly subscription = new Subscription();

  ngOnInit(): void {
    this.subscription.add(
      this.auth.session$.subscribe((session) => {
        if (session?.role === 'masseur') {
          this.loadPendingApprovals();
          return;
        }

        this.pendingApprovals = 0;
      })
    );

    this.subscription.add(
      this.router.events.pipe(filter((event): event is NavigationEnd => event instanceof NavigationEnd)).subscribe(() => {
        if (this.auth.session?.role === 'masseur') {
          this.loadPendingApprovals();
        }
      })
    );

    this.subscription.add(
      interval(60000).subscribe(() => {
        if (this.auth.session?.role === 'masseur') {
          this.loadPendingApprovals();
        }
      })
    );
  }

  ngOnDestroy(): void {
    this.subscription.unsubscribe();
  }

  logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/');
  }

  private loadPendingApprovals(): void {
    this.appointments.list().subscribe({
      next: (appointments) => {
        this.pendingApprovals = appointments.filter((appointment) => appointment.status === 'pending').length;
      },
      error: () => {
        this.pendingApprovals = 0;
      }
    });
  }
}
