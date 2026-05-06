import { Component, OnInit, inject } from '@angular/core';
import { DatePipe, NgFor, NgIf } from '@angular/common';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { Appointment, MassageType } from '../../../core/models/api.models';
import { AppointmentService } from '../../../core/services/appointment.service';
import { CatalogService } from '../../../core/services/catalog.service';
import { forkJoin } from 'rxjs';

@Component({
  selector: 'app-my-bookings',
  standalone: true,
  imports: [NgFor, NgIf, DatePipe, MatButtonModule, MatCardModule],
  templateUrl: './my-bookings.component.html',
  styleUrl: './my-bookings.component.scss'
})
export class MyBookingsComponent implements OnInit {
  private readonly appointmentsService = inject(AppointmentService);
  private readonly catalog = inject(CatalogService);

  appointments: Appointment[] = [];
  massageTypes: MassageType[] = [];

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

  statusText(status: Appointment['status']): string {
    const labels: Record<Appointment['status'], string> = {
      pending: 'Visszaigazolásra vár',
      confirmed: 'Elfogadva',
      cancelled: 'Elutasítva',
      completed: 'Teljesítve',
      no_show: 'Nem jelentél meg'
    };
    return labels[status];
  }
}
