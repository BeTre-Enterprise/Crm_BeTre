/* eslint-disable */

/**
 * Where the lead sits in the intake flow. Processed and Discarded are terminal: conversion and discard are what triage measures, and undoing them through the screen would erase the measurement instead of correcting it.
 */
export type LeadStatus = 'Created' | 'Emailed' | 'Processed' | 'Discarded';

