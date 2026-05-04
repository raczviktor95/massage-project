import { Routes } from '@angular/router';
import { LoginComponent } from './features/auth/login/login.component';
import { RegisterComponent } from './features/auth/register/register.component';
import { BookingComponent } from './features/booking/booking.component';
import { MyBookingsComponent } from './features/customer/my-bookings/my-bookings.component';
import { AvailabilityComponent } from './features/masseur/availability/availability.component';
import { MasseurCalendarComponent } from './features/masseur/calendar/masseur-calendar.component';
import { masseurGuard } from './core/guards/masseur.guard';
import { customerGuard } from './core/guards/customer.guard';

export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'booking' },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'booking', component: BookingComponent },
  { path: 'my-bookings', component: MyBookingsComponent, canActivate: [customerGuard] },
  { path: 'masseur/availability', component: AvailabilityComponent, canActivate: [masseurGuard] },
  { path: 'masseur/calendar', component: MasseurCalendarComponent, canActivate: [masseurGuard] },
  { path: '**', redirectTo: 'booking' }
];
