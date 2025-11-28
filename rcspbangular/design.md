# Manage Applicant Details – Design Notes

Source prompt provided by product/design for the “Manage Applicant Details” view. Keep this handy for any future refinements.

```
'use client';

import * as React from 'react';
import { zodResolver } from '@hookform/resolvers/zod';
import { useForm } from 'react-hook-form';
import * as z from 'zod';
import { Button } from "@/components/ui/button";
import { Card, CardContent, CardDescription, CardHeader, CardTitle } from "@/components/ui/card";
import { Form, FormControl, FormDescription, FormField, FormItem, FormLabel, FormMessage } from '@/components/ui/form';
import { Input } from "@/components/ui/input";
import { Select, SelectContent, SelectItem, SelectTrigger, SelectValue } from "@/components/ui/select";
import { Checkbox } from '@/components/ui/checkbox';
import { UserPlus, Save, Loader2, KeyRound } from "lucide-react";
import { useToast } from '@/hooks/use-toast';
import { UserRole } from '@/types';
import { useRouter } from 'next/navigation';
import { createUser } from '@/lib/api';

const newUserSchema = z.object({
  fullName: z.string().min(3, { message: "Full name must be at least 3 characters." }),
  email: z.string().email({ message: "Please enter a valid email address." }),
  role: z.nativeEnum(UserRole, { errorMap: () => ({ message: "Please select a user role." }) }),
  mobile: z.string().regex(/^\d{10}$/, { message: "Mobile number must be 10 digits." }),
  password: z.string().min(8, { message: "Password must be at least 8 characters." }),
  sendActivation: z.boolean().default(false),
});

type NewUserFormValues = z.infer<typeof newUserSchema>;

const ALL_ROLES = Object.values(UserRole);


export default function AddUserPage() {
  const { toast } = useToast();
  const router = useRouter();
  const [isLoading, setIsLoading] = React.useState(false);

  const form = useForm<NewUserFormValues>({
    resolver: zodResolver(newUserSchema),
    defaultValues: {
      fullName: "",
      email: "",
      mobile: "",
      password: "",
      sendActivation: true,
    },
  });

  const onSubmit = async (data: NewUserFormValues) => {
    setIsLoading(true);
    try {
      const newUser = {
        name: data.fullName,
        email: data.email,
        role: data.role,
        mobile: data.mobile,
      };
      await createUser(newUser as any); // password not part of User type
      toast({
        title: "User Created Successfully",
        description: `An account for ${data.fullName} (${data.role}) has been created.`,
      });
      form.reset();
      router.push('/dashboard/user-management/all-users');
    } catch(error) {
      toast({
        variant: "destructive",
        title: "Error",
        description: "Failed to create user. Please try again.",
      });
    } finally {
      setIsLoading(false);
    }
  };

  return (
    <div className="space-y-6">
      <h1 className="text-3xl font-bold tracking-tight font-headline">Add New User</h1>
      <Card>
        <CardHeader>
          <CardTitle className="font-headline flex items-center">
            <UserPlus className="mr-2 h-6 w-6 text-primary" />
            Create User Account
          </CardTitle>
          <CardDescription>Fill in the details to create a new user account. An initial password will be set.</CardDescription>
        </CardHeader>
        <CardContent>
          <Form {...form}>
            <form onSubmit={form.handleSubmit(onSubmit)} className="space-y-6">
              <div className="grid grid-cols-1 md:grid-cols-2 gap-6">
                <FormField
                  control={form.control}
                  name="fullName"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel>Full Name</FormLabel>
                      <FormControl>
                        <Input placeholder="Enter full name" {...field} autoComplete="name" />
                      </FormControl>
                      <FormMessage />
                    </FormItem>
                  )}
                />
                 <FormField
                  control={form.control}
                  name="email"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel>Email Address</FormLabel>
                      <FormControl>
                        <Input type="email" placeholder="Enter email address" {...field} autoComplete="email"/>
                      </FormControl>
                      <FormMessage />
                    </FormItem>
                  )}
                />
                 <FormField
                  control={form.control}
                  name="mobile"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel>Mobile Number</FormLabel>
                      <FormControl>
                        <Input type="tel" placeholder="Enter 10-digit mobile number" {...field} autoComplete="tel"/>
                      </FormControl>
                      <FormMessage />
                    </FormItem>
                  )}
                />
                <FormField
                  control={form.control}
                  name="role"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel>User Role</FormLabel>
                       <Select onValueChange={field.onChange} defaultValue={field.value}>
                        <FormControl>
                          <SelectTrigger>
                            <SelectValue placeholder="Select a role" />
                          </SelectTrigger>
                        </FormControl>
                        <SelectContent>
                          {ALL_ROLES.map(role => (
                            <SelectItem key={role} value={role}>{role}</SelectItem>
                          ))}
                        </SelectContent>
                      </Select>
                      <FormMessage />
                    </FormItem>
                  )}
                />
                 <FormField
                  control={form.control}
                  name="password"
                  render={({ field }) => (
                    <FormItem>
                      <FormLabel>Set Temporary Password</FormLabel>
                      <FormControl>
                        <div className="relative">
                           <KeyRound className="absolute left-2.5 top-2.5 h-4 w-4 text-muted-foreground" />
                           <Input type="password" placeholder="Enter temporary password" {...field} className="pl-8" autoComplete="new-password"/>
                        </div>
                      </FormControl>
                      <FormMessage />
                    </FormItem>
                  )}
                />
                <div className="md:col-span-2 flex items-center space-x-2 pt-4">
                  <FormField
                    control={form.control}
                    name="sendActivation"
                    render={({ field }) => (
                        <FormItem className="flex flex-row items-start space-x-3 space-y-0">
                           <FormControl>
                             <Checkbox checked={field.value} onCheckedChange={field.onChange} />
                           </FormControl>
                           <div className="space-y-1 leading-none">
                              <FormLabel>Send activation email to user</FormLabel>
                              <FormDescription>The user will receive an email with their credentials and a link to set their final password.</FormDescription>
                           </div>
                        </FormItem>
                    )}
                    />
                </div>
              </div>
              <div className="flex justify-end">
                <Button type="submit" disabled={isLoading} className="min-h-[44px]">
                  {isLoading ? <Loader2 className="mr-2 h-4 w-4 animate-spin" /> : <Save className="mr-2 h-4 w-4" />}
                  {isLoading ? 'Creating User...' : 'Create User'}
                </Button>
              </div>
            </form>
          </Form>
        </CardContent>
      </Card>
    </div>
  );
}
```

Design intent screenshot reference: `docs/design/manage-profile-add-user.png` (provided separately).
