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
  selector: '[appHasRole]',
})
export class HasRoleDirective implements OnInit, OnDestroy {
  private roleNames: string | string[] | null = null;
  private hasView = false;
  private readonly subscription = new Subscription();

  constructor(
    private readonly templateRef: TemplateRef<unknown>,
    private readonly viewContainer: ViewContainerRef,
    private readonly permissionService: PermissionService
  ) {}

  @Input()
  set appHasRole(value: string | string[] | null) {
    this.roleNames = value;
    this.updateView();
  }

  ngOnInit(): void {
    this.subscription.add(
      this.permissionService.currentUser$.subscribe(() => this.updateView())
    );
  }

  ngOnDestroy(): void {
    this.subscription.unsubscribe();
  }

  private updateView(): void {
    if (this.checkRoles()) {
      if (!this.hasView) {
        this.viewContainer.createEmbeddedView(this.templateRef);
        this.hasView = true;
      }
      return;
    }

    this.viewContainer.clear();
    this.hasView = false;
  }

  private checkRoles(): boolean {
    if (!this.roleNames) {
      return false;
    }

    if (Array.isArray(this.roleNames)) {
      return this.permissionService.hasAnyRole(this.roleNames);
    }

    return this.permissionService.hasRole(this.roleNames);
  }
}
