import { Routes } from '@angular/router';
import { LoginComponent } from './features/auth/login/login.component';
import { RegisterComponent } from './features/auth/register/register.component';
import { AdminMasseursComponent } from './features/admin/masseurs/admin-masseurs.component';
import { AdminSettingsComponent } from './features/admin/settings/admin-settings.component';
import { AdminArticlesComponent } from './features/admin/articles/admin-articles.component';
import { HomeComponent } from './features/home/home.component';
import { BookingComponent } from './features/booking/booking.component';
import { MyBookingsComponent } from './features/customer/my-bookings/my-bookings.component';
import { CustomerReviewsComponent } from './features/customer/reviews/customer-reviews.component';
import { AvailabilityComponent } from './features/masseur/availability/availability.component';
import { MasseurCalendarComponent } from './features/masseur/calendar/masseur-calendar.component';
import { MassageTypesComponent } from './features/masseur/massage-types/massage-types.component';
import { MasseurProfileComponent } from './features/masseur/profile/masseur-profile.component';
import { masseurGuard } from './core/guards/masseur.guard';
import { customerGuard } from './core/guards/customer.guard';
import { adminGuard } from './core/guards/admin.guard';

export const routes: Routes = [
  { path: '', component: HomeComponent },
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { path: 'booking', component: BookingComponent },
  { path: 'admin/settings', component: AdminSettingsComponent, canActivate: [adminGuard] },
  { path: 'admin/masseurs', component: AdminMasseursComponent, canActivate: [adminGuard] },
  { path: 'admin/massage-types', component: MassageTypesComponent, canActivate: [adminGuard] },
  { path: 'admin/articles', component: AdminArticlesComponent, canActivate: [adminGuard] },
  { path: 'my-bookings', component: MyBookingsComponent, canActivate: [customerGuard] },
  { path: 'reviews', component: CustomerReviewsComponent, canActivate: [customerGuard] },
  { path: 'masseur/availability', component: AvailabilityComponent, canActivate: [masseurGuard] },
  { path: 'masseur/calendar', component: MasseurCalendarComponent, canActivate: [masseurGuard] },
  { path: 'masseur/massage-types', component: MassageTypesComponent, canActivate: [masseurGuard] },
  { path: 'masseur/profile', component: MasseurProfileComponent, canActivate: [masseurGuard] },
  { path: '**', redirectTo: '' }
];
