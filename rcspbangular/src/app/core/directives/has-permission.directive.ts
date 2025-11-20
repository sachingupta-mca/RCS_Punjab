import {
  Directive,
  Input,
  TemplateRef,
  ViewContainerRef,
  OnDestroy,
  OnInit,
} from '@angular/core';
import { Subscription } from 'rxjs';
import { PermissionService } from '../services/permission.service';

@Directive({
  standalone: true,
  selector: '[appHasPermission]',
})
export class HasPermissionDirective implements OnInit, OnDestroy {
  private viewRefSubscription?: Subscription;
  private hasView = false;
  private requiredPermissions: string | string[] | null = null;

  constructor(
    private readonly templateRef: TemplateRef<unknown>,
    private readonly viewContainer: ViewContainerRef,
    private readonly permissionService: PermissionService
  ) {}

  @Input()
  set appHasPermission(value: string | string[] | null) {
    this.requiredPermissions = value;
    this.renderView();
  }

  ngOnInit(): void {
    this.viewRefSubscription = this.permissionService.currentUser$.subscribe(
      () => this.renderView()
    );
  }

  ngOnDestroy(): void {
    this.viewRefSubscription?.unsubscribe();
  }

  private renderView(): void {
    if (this.checkPermissions()) {
      if (!this.hasView) {
        this.viewContainer.createEmbeddedView(this.templateRef);
        this.hasView = true;
      }
      return;
    }

    this.viewContainer.clear();
    this.hasView = false;
  }

  private checkPermissions(): boolean {
    if (!this.requiredPermissions) {
      return false;
    }

    if (Array.isArray(this.requiredPermissions)) {
      return this.permissionService.hasAnyPermission(this.requiredPermissions);
    }

    return this.permissionService.hasPermission(this.requiredPermissions);
  }
}
