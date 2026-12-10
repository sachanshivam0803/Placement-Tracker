import { Component, OnInit, signal } from '@angular/core';
import { DatePipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { OffersService } from '../../../core/offers.service';
import { Offer } from '../../../core/models';

@Component({
  selector: 'app-student-offers',
  imports: [DatePipe, RouterLink],
  templateUrl: './offers.html',
  styleUrl: './offers.css'
})
export class StudentOffers implements OnInit {
  offers = signal<Offer[]>([]);
  loading = signal(true);
  error = signal('');
  notice = signal('');
  respondingId = signal<number | null>(null);
  downloadingId = signal<number | null>(null);

  // Which offer is waiting for a "yes, really" confirmation
  confirmingId = signal<number | null>(null);
  confirmAction = signal<'accept' | 'decline' | null>(null);

  constructor(private offersService: OffersService) {}

  ngOnInit() {
    this.load();
  }

  load() {
    this.loading.set(true);

    this.offersService.getMine().subscribe({
      next: (offers) => {
        this.offers.set(offers);
        this.loading.set(false);
      },
      error: () => {
        this.error.set('Could not load your offers. Is the API running?');
        this.loading.set(false);
      }
    });
  }

  isPastDeadline(offer: Offer): boolean {
    return new Date(offer.responseDeadline).getTime() < Date.now();
  }

  startRespond(offer: Offer, action: 'accept' | 'decline') {
    this.error.set('');
    this.notice.set('');
    this.confirmingId.set(offer.id);
    this.confirmAction.set(action);
  }

  cancelRespond() {
    this.confirmingId.set(null);
    this.confirmAction.set(null);
  }

  respond(offer: Offer) {
    const action = this.confirmAction();
    if (!action) {
      return;
    }

    this.error.set('');
    this.notice.set('');
    this.respondingId.set(offer.id);

    const request = action === 'accept'
      ? this.offersService.accept(offer.id)
      : this.offersService.decline(offer.id);

    request.subscribe({
      next: (updated) => {
        this.offers.update((offers) =>
          offers.map((item) => (item.id === updated.id ? updated : item))
        );
        this.respondingId.set(null);
        this.confirmingId.set(null);
        this.confirmAction.set(null);
        this.notice.set(
          action === 'accept'
            ? `You accepted the offer from ${updated.companyName}.`
            : `You declined the offer from ${updated.companyName}.`
        );
      },
      error: (response) => {
        this.respondingId.set(null);
        this.error.set(response.error?.message ?? 'Could not respond to the offer.');
      }
    });
  }

  downloadLetter(offer: Offer) {
    this.error.set('');
    this.notice.set('');
    this.downloadingId.set(offer.id);

    this.offersService.downloadLetter(offer.id).subscribe({
      next: (blob) => {
        const url = URL.createObjectURL(blob);
        const link = document.createElement('a');
        link.href = url;
        link.download = offer.letterFileName ?? `offer-letter-${offer.id}.pdf`;
        link.click();
        URL.revokeObjectURL(url);
        this.downloadingId.set(null);
        this.notice.set('Offer letter downloaded.');
      },
      error: () => {
        this.downloadingId.set(null);
        this.error.set('Could not download the offer letter.');
      }
    });
  }
}
