import { Component, OnInit, inject } from '@angular/core';
import { DatePipe, NgFor, NgIf } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { Appointment, MassageType } from '../../../core/models/api.models';
import { AppointmentService } from '../../../core/services/appointment.service';
import { CatalogService } from '../../../core/services/catalog.service';

@Component({
  selector: 'app-masseur-calendar',
  standalone: true,
  imports: [NgFor, NgIf, DatePipe, FormsModule, MatButtonModule, MatCardModule, MatSnackBarModule],
  templateUrl: './masseur-calendar.component.html',
  styleUrl: './masseur-calendar.component.scss'
})
export class MasseurCalendarComponent implements OnInit {
  private readonly appointmentsService = inject(AppointmentService);
  private readonly catalog = inject(CatalogService);
  private readonly snackBar = inject(MatSnackBar);

  appointments: Appointment[] = [];
  massageTypes: MassageType[] = [];
  moveValues: Record<string, string> = {};

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    forkJoin({
      appointments: this.appointmentsService.list(),
      massageTypes: this.catalog.massageTypes$
    }).subscribe(({ appointments, massageTypes }) => {
      this.appointments = [...appointments].sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());
      this.massageTypes = massageTypes;
    });
  }

  massageTypeName(id: string): string {
    return this.massageTypes.find((type) => type.id === id)?.name || 'Masszázs';
  }

  confirm(id: string): void {
    this.appointmentsService.confirm(id).subscribe({
      next: () => this.afterAction('Foglalás elfogadva.'),
      error: (error) => this.showError(error)
    });
  }

  reject(id: string): void {
    this.appointmentsService.reject(id).subscribe({
      next: () => this.afterAction('Foglalás elutasítva.'),
      error: (error) => this.showError(error)
    });
  }

  move(id: string): void {
    const value = this.moveValues[id];
    if (!value) {
      this.snackBar.open('Adj meg új időpontot.', 'OK', { duration: 3000 });
      return;
    }

    this.appointmentsService.move(id, new Date(value).toISOString()).subscribe({
      next: () => this.afterAction('Foglalás mozgatva.'),
      error: (error) => this.showError(error)
    });
  }

  private afterAction(message: string): void {
    this.snackBar.open(message, 'OK', { duration: 2500 });
    this.load();
  }

  private showError(error: { error?: { message?: string } }): void {
    this.snackBar.open(error.error?.message || 'A művelet sikertelen.', 'OK', { duration: 4000 });
  }
}
