import { Component } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';

type NotificationType =
  | 'guideline'
  | 'deadline'
  | 'maintenance'
  | 'circular'
  | 'update'
  | 'result';
type NotificationCard = {
  title: string;
  date: string;
  time: string;
  href: string;
  type: NotificationType;
};

@Component({
    selector: 'app-home',
    imports: [CommonModule, RouterLink],
    templateUrl: './home.component.html',
    styleUrl: './home.component.scss'
})
export class HomeComponent {
  readonly heroBackdrop = ['1920', '700'];

  readonly marqueeMessages = [
    {
      text: 'Annual Return filing deadline for FY 2023-24 is 30th September 2024.'
    },
    {
      text: 'New guidelines for Housing Society elections have been issued. Check the circulars section.'
    },
    {
      text: 'The portal will be under maintenance on Sunday from 2 AM to 4 AM.'
    }
  ];
  readonly marqueeTrack = [...this.marqueeMessages, ...this.marqueeMessages];

  readonly statistics = [
    {
      label: 'Applications Submitted',
      value: '1,25,432',
      description: 'Total applications received on the portal.',
      icon: 'description'
    },
    {
      label: 'Applications Approved',
      value: '1,15,210',
      description: 'Total applications successfully processed and approved.',
      icon: 'task_alt'
    },
    {
      label: 'Applications Rejected',
      value: '5,120',
      description: 'Applications rejected due to various reasons.',
      icon: 'warning'
    },
    {
      label: 'Certificates Issued',
      value: '1,15,100',
      description: 'Official certificates and orders digitally issued.',
      icon: 'workspace_premium'
    }
  ];

  readonly services = [
    {
      icon: 'how_to_reg',
      title: 'New Registration',
      description: 'Register a new cooperative society online.',
      link: '/register'
    },
    {
      icon: 'draw',
      title: 'Amendment of Bye-Laws',
      description: 'Propose and track changes to society bye-laws.',
      link: '#'
    },
    {
      icon: 'assignment',
      title: 'Annual Returns',
      description: "File your society's mandatory annual returns.",
      link: '#'
    },
    {
      icon: 'query_stats',
      title: 'Track Applications',
      description: 'Check the status of all your submissions.',
      link: '#'
    },
    {
      icon: 'gavel',
      title: 'Raise a Grievance',
      description: 'Submit a grievance for redressal by the department.',
      link: '#'
    }
  ];

  readonly notifications: NotificationCard[] = [
    {
      title: 'New Guidelines for Housing Society Elections Issued',
      date: '2024-07-28',
      time: '04:30 PM',
      href: '#',
      type: 'guideline'
    },
    {
      title: 'Annual Return Filing Deadline Approaching',
      date: '2024-07-25',
      time: '11:00 AM',
      href: '/annual-returns/new',
      type: 'deadline'
    },
    {
      title: 'Portal Maintenance Scheduled for Sunday',
      date: '2024-07-24',
      time: '09:00 PM',
      href: '#',
      type: 'maintenance'
    },
    {
      title: 'Circular on Updated Audit Procedures (FY 2024-25)',
      date: '2024-07-22',
      time: '12:00 PM',
      href: '#',
      type: 'circular'
    },
    {
      title: 'Model Bye-laws for Credit Societies Updated',
      date: '2024-07-20',
      time: '10:00 AM',
      href: '#',
      type: 'update'
    },
    {
      title: 'Results of Departmental Training Program Announced',
      date: '2024-07-18',
      time: '05:00 PM',
      href: '#',
      type: 'result'
    }
  ];

  readonly statsDate = new Intl.DateTimeFormat('en-GB', {
    day: 'numeric',
    month: 'long',
    year: 'numeric'
  }).format(new Date());

  isInternalLink(link: string): boolean {
    return link.startsWith('/');
  }

  notificationIcon(type: NotificationType): string {
    const iconMap: Record<NotificationType, string> = {
      deadline: 'schedule',
      maintenance: 'build',
      guideline: 'menu_book',
      update: 'autorenew',
      circular: 'article',
      result: 'flag'
    };
    return iconMap[type];
  }
}
