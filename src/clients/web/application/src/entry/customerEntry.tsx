import { createContext, useContext } from "react";
import type { TenantApplicationCode } from "../application-context/contracts";

export interface CustomerEntryState {
  applicationCode: TenantApplicationCode;
  instanceId: string;
}

const CustomerEntryContext = createContext<CustomerEntryState | null>(null);

export const CustomerEntryProvider = CustomerEntryContext.Provider;

export function useCustomerEntry(): CustomerEntryState | null {
  return useContext(CustomerEntryContext);
}
