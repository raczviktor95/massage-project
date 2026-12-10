import { DatePipe, NgFor, NgIf } from '@angular/common';
import { Component, OnInit, inject, ChangeDetectionStrategy } from '@angular/core';
import { forkJoin } from 'rxjs';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { Appointment, MassageType, Masseur } from '../../../core/models/api.models';
import { AppointmentService } from '../../../core/services/appointment.service';
import { CatalogService } from '../../../core/services/catalog.service';

@Component({
  selector: 'app-my-bookings',
  standalone: true,
  imports: [NgFor, NgIf, DatePipe, MatButtonModule, MatCardModule],
  templateUrl: './my-bookings.component.html',
  changeDetection: ChangeDetectionStrategy.Eager,
  styleUrl: './my-bookings.component.scss'
})
export class MyBookingsComponent implements OnInit {
  private readonly appointmentsService = inject(AppointmentService);
  private readonly catalog = inject(CatalogService);

  appointments: Appointment[] = [];
  massageTypes: MassageType[] = [];
  masseurs: Masseur[] = [];

  ngOnInit(): void {
    this.load();
  }

  load(): void {
    forkJoin({
      appointments: this.appointmentsService.list(),
      massageTypes: this.catalog.massageTypes$,
      masseurs: this.catalog.masseurs$
    }).subscribe(({ appointments, massageTypes, masseurs }) => {
      this.appointments = [...appointments].sort((a, b) => new Date(a.startTime).getTime() - new Date(b.startTime).getTime());
      this.massageTypes = massageTypes;
      this.masseurs = masseurs;
    });
  }

  massageTypeName(id: string): string {
    return this.massageTypes.find((type) => type.id === id)?.name || 'Masszázs';
  }

  masseurName(id: string): string {
    const masseur = this.masseurs.find((item) => item.userId === id || item.id === id);
    return masseur ? `${masseur.firstName} ${masseur.lastName}` : 'Masszőr';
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
