#!/bin/bash

# Set the size of the swap file
SWAP_SIZE="1000M"
SWAP_FILE="/swapfile"

# Step 1: Create a swap file with the specified size
fallocate -l $SWAP_SIZE $SWAP_FILE

# Step 2: Set the correct permissions for the swap file
chmod 600 $SWAP_FILE

# Step 3: Format the file as swap
mkswap $SWAP_FILE

# Step 4: Enable the swap file
swapon $SWAP_FILE

# Step 5: Verify the swap is active
echo "Swap space added:"
swapon --show

# Step 6: Make the swap permanent by adding it to /etc/fstab
echo "$SWAP_FILE none swap sw 0 0" | tee -a /etc/fstab
